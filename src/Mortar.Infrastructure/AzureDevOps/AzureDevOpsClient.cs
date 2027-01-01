using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Mortar.Core;

namespace Mortar.Infrastructure.AzureDevOps;

/// <summary>
/// Reads sprints from Azure DevOps with a personal access token: one query for the work items of the sprints and
/// the tasks under them, then their fields, 200 at a time. A user story, or whatever else stands in a sprint that
/// is no task, is an item, and its tasks are its subtasks; what was removed there is left out.
/// </summary>
public sealed class AzureDevOpsClient(HttpClient http, IOptions<AzureDevOpsOptions> options) : IExternalSource
{
    private const string ApiVersion = "7.1";

    // The most ids the service takes in one request for fields.
    private const int BatchSize = 200;

    private const string Rank = "Microsoft.VSTS.Common.StackRank";

    private static readonly string[] _fields = ["System.Id", "System.Title", "System.State", "System.AssignedTo", "System.IterationPath", Rank];

    public async Task<IReadOnlyList<ExternalSprint>> GetSprintsAsync(IReadOnlyList<string> sprints, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(sprints);

        if (sprints.Count == 0) return [];

        var settings = options.Value;
        var paths = sprints.Select(sprint => PathOf(sprint, settings.Project)).ToList();

        try
        {
            var links = await GetLinksAsync(settings, paths, token);
            var workItems = await GetWorkItemsAsync(settings, [.. links.Select(link => link.Id).Concat(links.Select(link => link.ParentId).OfType<int>()).Distinct()], token);

            return [.. paths.Select(path => new ExternalSprint(NameOf(path), ItemsOf(path, links, workItems)))];
        }
        catch (HttpRequestException exception)
        {
            throw new ExternalSourceException($"Azure DevOps could not be reached: {exception.Message}", exception);
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            throw new ExternalSourceException("Azure DevOps answered something that is no list of work items.", exception);
        }
    }

    /// <summary>
    /// The iteration path of a sprint: its name under the project, unless the whole path was given.
    /// </summary>
    public static string PathOf(string sprint, string project)
    {
        ArgumentNullException.ThrowIfNull(sprint);

        return sprint.Contains('\\', StringComparison.Ordinal) ? sprint.Trim() : $"{project}\\{sprint.Trim()}";
    }

    private static string NameOf(string path) => path[(path.LastIndexOf('\\') + 1)..];

    // The items of one sprint in the backlog's order, each with its tasks in theirs.
    private static List<ExternalItem> ItemsOf(string path, List<(int Id, int? ParentId)> links, Dictionary<int, (ExternalItem Item, string IterationPath, double Rank)> workItems)
    {
        var children = links.Where(link => link.ParentId is not null).ToLookup(link => link.ParentId, link => link.Id);

        return [.. links
            .Where(link => link.ParentId is null)
            .Where(link => workItems.ContainsKey(link.Id))
            .Select(link => workItems[link.Id])
            .Where(workItem => string.Equals(workItem.IterationPath, path, StringComparison.OrdinalIgnoreCase))
            .OrderBy(workItem => workItem.Rank)
            .ThenBy(workItem => workItem.Item.Id)
            .Select(workItem => workItem.Item with
            {
                ChildItems = [.. children[workItem.Item.Id]
                    .Where(workItems.ContainsKey)
                    .Select(id => workItems[id])
                    .OrderBy(child => child.Rank)
                    .ThenBy(child => child.Item.Id)
                    .Select(child => child.Item)]
            })];
    }

    // Every work item of the sprints that is no task, epic or feature, with the tasks right under it: a line
    // without a source is such an item, a line with one is a task and its parent.
    private async Task<List<(int Id, int? ParentId)>> GetLinksAsync(AzureDevOpsOptions settings, List<string> paths, CancellationToken token)
    {
        var query = $"""
            SELECT [System.Id] FROM WorkItemLinks
            WHERE ([Source].[System.IterationPath] IN ({string.Join(", ", paths.Select(Quoted))})
                AND [Source].[System.WorkItemType] NOT IN ('Task', 'Epic', 'Feature')
                AND [Source].[System.State] <> 'Removed')
                AND ([System.Links.LinkType] = 'System.LinkTypes.Hierarchy-Forward')
                AND ([Target].[System.WorkItemType] = 'Task' AND [Target].[System.State] <> 'Removed')
            MODE (MayContain)
            """;

        using var answer = await SendAsync(settings, "wiql", new { query }, token);

        if (!answer.RootElement.TryGetProperty("workItemRelations", out var relations)) return [];

        return [.. relations.EnumerateArray().Select(relation => (
            relation.GetProperty("target").GetProperty("id").GetInt32(),
            relation.TryGetProperty("source", out var source) && source.ValueKind == JsonValueKind.Object ? source.GetProperty("id").GetInt32() : (int?)null))];
    }

    private async Task<Dictionary<int, (ExternalItem Item, string IterationPath, double Rank)>> GetWorkItemsAsync(AzureDevOpsOptions settings, int[] ids, CancellationToken token)
    {
        Dictionary<int, (ExternalItem Item, string IterationPath, double Rank)> workItems = [];

        foreach (var batch in ids.Chunk(BatchSize))
        {
            using var answer = await SendAsync(settings, "workitemsbatch", new { ids = batch, fields = _fields }, token);

            foreach (var value in answer.RootElement.GetProperty("value").EnumerateArray())
            {
                var workItem = Read(value, settings);

                workItems[workItem.Item.Id] = workItem;
            }
        }

        return workItems;
    }

    private static (ExternalItem Item, string IterationPath, double Rank) Read(JsonElement value, AzureDevOpsOptions settings)
    {
        var id = value.GetProperty("id").GetInt32();
        var fields = value.GetProperty("fields");

        ExternalItem item = new()
        {
            Id = id,
            Title = Text(fields, "System.Title") ?? "",
            State = Text(fields, "System.State") ?? "",
            AssignedTo = Text(fields, "System.AssignedTo"),
            Address = $"{settings.Address.TrimEnd('/')}/{Uri.EscapeDataString(settings.Organisation)}/{Uri.EscapeDataString(settings.Project)}/_workitems/edit/{id.ToString(CultureInfo.InvariantCulture)}"
        };

        var rank = fields.TryGetProperty(Rank, out var ranked) && ranked.ValueKind == JsonValueKind.Number ? ranked.GetDouble() : double.MaxValue;

        return (item, Text(fields, "System.IterationPath") ?? "", rank);
    }

    // A field that is a text, or a person, of whom the name is taken; a field that is not there is null.
    private static string? Text(JsonElement fields, string name)
    {
        if (!fields.TryGetProperty(name, out var field)) return null;

        return field.ValueKind switch
        {
            JsonValueKind.String => field.GetString(),
            JsonValueKind.Object when field.TryGetProperty("displayName", out var displayName) => displayName.GetString(),
            _ => null
        };
    }

    private static string Quoted(string text) => $"'{text.Replace("'", "''", StringComparison.Ordinal)}'";

    private async Task<JsonDocument> SendAsync(AzureDevOpsOptions settings, string resource, object body, CancellationToken token)
    {
        using HttpRequestMessage request = new(HttpMethod.Post, $"{settings.Address.TrimEnd('/')}/{Uri.EscapeDataString(settings.Organisation)}/{Uri.EscapeDataString(settings.Project)}/_apis/wit/{resource}?api-version={ApiVersion}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.ASCII.GetBytes($":{settings.Token}")));
        request.Headers.Accept.ParseAdd("application/json");
        request.Content = JsonContent.Create(body);

        using var response = await http.SendAsync(request, token);

        // A token that is wrong or past its day is answered with a sign-in page, and not always with an error.
        if (response.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.NonAuthoritativeInformation
            || (response.IsSuccessStatusCode && response.Content.Headers.ContentType?.MediaType != "application/json"))
        {
            throw new ExternalSourceException("Azure DevOps did not accept the token. It may be wrong, past its day, or without the right to read work items.");
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new ExternalSourceException($"Azure DevOps answered {(int)response.StatusCode} {response.ReasonPhrase}. Check the organisation, the project and the names of the sprints.");
        }

        return await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(token), cancellationToken: token);
    }
}