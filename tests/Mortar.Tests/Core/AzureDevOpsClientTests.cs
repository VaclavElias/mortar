using System.Net;
using System.Text;
using Microsoft.Extensions.Options;
using Mortar.Infrastructure.AzureDevOps;

namespace Mortar.Tests.Core;

/// <summary>
/// The client of Azure DevOps against answers written for the tests, in the shape the service gives them: what it
/// asks for, and what it makes of the answer. The organisation, the sprints and the work items are made up.
/// </summary>
public sealed class AzureDevOpsClientTests : IDisposable
{
    private readonly FakeService _service = new();
    private readonly HttpClient _http;
    private readonly AzureDevOpsClient _client;

    public AzureDevOpsClientTests()
    {
        AzureDevOpsOptions options = new() { Organisation = "fabrikam", Project = "Garden Shed", Token = "made-up-token", MortarProjectId = 1, UserId = 1 };

        _http = new(_service);
        _client = new(_http, Options.Create(options));
    }

    public void Dispose()
    {
        _http.Dispose();
        _service.Dispose();
    }

    [Fact]
    public async Task ASprint_HasItsStoriesInTheBacklogsOrder_EachWithItsTasks()
    {
        _service.Links = """
            {"queryType":"oneHop","workItemRelations":[
                {"rel":null,"source":null,"target":{"id":10}},
                {"rel":"System.LinkTypes.Hierarchy-Forward","source":{"id":10},"target":{"id":12}},
                {"rel":"System.LinkTypes.Hierarchy-Forward","source":{"id":10},"target":{"id":11}},
                {"target":{"id":20}},
                {"rel":null,"source":null,"target":{"id":30}}]}
            """;
        _service.WorkItems =
        [
            WorkItem(10, "Paint the shed", "Active", @"Garden Shed\Sprint 1", 2, "Ada Example"),
            WorkItem(11, "Buy the paint", "Closed", @"Garden Shed\Sprint 1", 1, null),
            WorkItem(12, "Sand the door", "New", @"Garden Shed\Sprint 1", 2, null),
            WorkItem(20, "Mend the roof", "New", @"Garden Shed\Sprint 1", 1, null),
            WorkItem(30, "Order the felt", "New", @"Garden Shed\Sprint 2", null, null)
        ];

        var sprints = await _client.GetSprintsAsync(["Sprint 2", "Sprint 1"], TestContext.Current.CancellationToken);

        sprints.Select(sprint => sprint.Name).Should().Equal("Sprint 2", "Sprint 1");
        sprints[0].Items.Select(item => item.Title).Should().Equal("Order the felt");
        sprints[1].Items.Select(item => item.Title).Should().Equal("Mend the roof", "Paint the shed");

        var story = sprints[1].Items[1];

        story.Should().Match<ExternalItem>(item => item.Id == 10 && item.State == "Active" && item.AssignedTo == "Ada Example" && item.Address == "https://dev.azure.com/fabrikam/Garden%20Shed/_workitems/edit/10");
        story.ChildItems.Select(child => child.Title).Should().Equal("Buy the paint", "Sand the door");
        story.DoneChildItems.Should().Be(1);
        sprints[1].Items[0].ChildItems.Should().BeEmpty();
    }

    [Fact]
    public async Task TheQuery_NamesTheSprintsPaths_AndTheTokenIsSentAsThePassword()
    {
        await _client.GetSprintsAsync(["Sprint 1", @"Another Team\Ada's sprint"], TestContext.Current.CancellationToken);

        var query = _service.Requests.Should().ContainSingle().Which;

        query.Address.Should().Be("https://dev.azure.com/fabrikam/Garden%20Shed/_apis/wit/wiql?api-version=7.1");
        query.Authorization.Should().Be("Basic " + Convert.ToBase64String(Encoding.ASCII.GetBytes(":made-up-token")));

        using var body = System.Text.Json.JsonDocument.Parse(query.Body);

        body.RootElement.GetProperty("query").GetString().Should().Contain(@"'Garden Shed\Sprint 1'").And.Contain(@"'Another Team\Ada''s sprint'").And.Contain("MODE (MayContain)");
    }

    [Fact]
    public async Task TheFields_AreAskedFor200AtATime()
    {
        _service.Links = "{\"workItemRelations\":[" + string.Join(",", Enumerable.Range(1, 450).Select(id => "{\"target\":{\"id\":" + id + "}}")) + "]}";
        _service.WorkItems = [.. Enumerable.Range(1, 450).Select(id => WorkItem(id, $"Item {id}", "New", @"Garden Shed\Sprint 1", id, null))];

        var sprints = await _client.GetSprintsAsync(["Sprint 1"], TestContext.Current.CancellationToken);

        sprints.Single().Items.Should().HaveCount(450);
        _service.Requests.Count(request => request.Address.Contains("workitemsbatch", StringComparison.Ordinal)).Should().Be(3);
    }

    [Fact]
    public async Task NoSprints_AskNothing()
    {
        (await _client.GetSprintsAsync([], TestContext.Current.CancellationToken)).Should().BeEmpty();

        _service.Requests.Should().BeEmpty();
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "application/json", "*did not accept the token*")]
    [InlineData(HttpStatusCode.NonAuthoritativeInformation, "text/html", "*did not accept the token*")]
    [InlineData(HttpStatusCode.OK, "text/html", "*did not accept the token*")]
    [InlineData(HttpStatusCode.NotFound, "application/json", "*answered 404*")]
    [InlineData(HttpStatusCode.BadRequest, "application/json", "*answered 400*")]
    public async Task ARefusal_SaysWhatToLookAt(HttpStatusCode status, string contentType, string message)
    {
        _service.Status = status;
        _service.ContentType = contentType;

        var reading = () => _client.GetSprintsAsync(["Sprint 1"], TestContext.Current.CancellationToken);

        await reading.Should().ThrowAsync<ExternalSourceException>().WithMessage(message);
    }

    [Fact]
    public async Task AnAnswerThatIsNoWorkItems_IsAnErrorOfTheSource()
    {
        _service.Links = """{"workItemRelations":[{"target":"not an object"}]}""";

        var reading = () => _client.GetSprintsAsync(["Sprint 1"], TestContext.Current.CancellationToken);

        await reading.Should().ThrowAsync<ExternalSourceException>().WithMessage("*no list of work items*");
    }

    private static string WorkItem(int id, string title, string state, string path, double? rank, string? assignedTo)
    {
        Dictionary<string, object> fields = new() { ["System.Id"] = id, ["System.Title"] = title, ["System.State"] = state, ["System.IterationPath"] = path };

        if (rank is not null) fields["Microsoft.VSTS.Common.StackRank"] = rank.Value;

        if (assignedTo is not null) fields["System.AssignedTo"] = new { displayName = assignedTo, uniqueName = "ada@example.com" };

        return System.Text.Json.JsonSerializer.Serialize(new { id, rev = 1, fields });
    }

    /// <summary>
    /// Answers as the service does: the links to the query, and to a request for fields those of the ids it names.
    /// </summary>
    private sealed class FakeService : HttpMessageHandler
    {
        internal string Links { get; set; } = """{"queryType":"oneHop","workItemRelations":[]}""";

        internal List<string> WorkItems { get; set; } = [];

        internal HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        internal string ContentType { get; set; } = "application/json";

        internal List<(string Address, string? Authorization, string Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = await request.Content!.ReadAsStringAsync(cancellationToken);

            Requests.Add((request.RequestUri!.AbsoluteUri, request.Headers.Authorization?.ToString(), body));

            var answer = request.RequestUri.AbsolutePath.EndsWith("wiql", StringComparison.Ordinal) ? Links : Fields(body);

            return new(Status) { Content = new StringContent(answer, Encoding.UTF8, ContentType) };
        }

        private string Fields(string body)
        {
            using var asked = System.Text.Json.JsonDocument.Parse(body);
            var ids = asked.RootElement.GetProperty("ids").EnumerateArray().Select(id => id.GetInt32()).ToHashSet();

            ids.Count.Should().BeLessThanOrEqualTo(200);

            var values = WorkItems.Where(workItem => ids.Any(id => workItem.Contains($"\"id\":{id},", StringComparison.Ordinal)));

            return $$"""{"count":{{ids.Count}},"value":[{{string.Join(",", values)}}]}""";
        }
    }
}