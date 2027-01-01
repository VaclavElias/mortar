using Microsoft.Extensions.Options;
using Mortar.Infrastructure.AzureDevOps;

namespace Mortar.Services;

/// <summary>
/// The sprints of an external source that a project is linked to, read for a page and changed nowhere. The trial
/// links one project of one user, in configuration (<see cref="AzureDevOpsOptions"/>): that user, on that
/// project, which must be the user's own, gets the sprints, and everybody else gets nothing. What was read is
/// kept in <see cref="ExternalSprintStore"/>, so a page shows it without asking the source again.
/// </summary>
public sealed class ExternalSprintQueries(CurrentUser currentUser, IDbContextFactory<MortarDbContext> contextFactory, IExternalSource source, IOptions<AzureDevOpsOptions> options, ExternalSprintStore store, TimeProvider clock)
{
    /// <summary>
    /// Whether the project is the one the signed-in user has linked. It asks the configuration alone, so a page
    /// can ask it for every card.
    /// </summary>
    public bool GetIsLinked(int projectId) => options.Value is { IsComplete: true } settings && settings.MortarProjectId == projectId && settings.UserId == currentUser.GetId();

    /// <summary>
    /// What was read for the project last, or null for a project that is not linked for the signed-in user.
    /// </summary>
    public async Task<ExternalLoad?> GetSprintsAsync(int projectId, CancellationToken token) =>
        await IsOwnLinkedProjectAsync(projectId, token) ? store.Get(currentUser.GetId(), projectId) : null;

    /// <summary>
    /// Reads the project's sprints from the source again and keeps them. A reading that fails keeps the sprints
    /// from before and says what went wrong.
    /// </summary>
    public async Task<ExternalLoad?> GetSprintsAfreshAsync(int projectId, CancellationToken token)
    {
        if (!await IsOwnLinkedProjectAsync(projectId, token)) return null;

        var userId = currentUser.GetId();
        var load = await ReadAsync(store.Get(userId, projectId), token);

        store.Set(userId, projectId, load);

        return load;
    }

    private async Task<ExternalLoad> ReadAsync(ExternalLoad before, CancellationToken token)
    {
        try
        {
            var sprints = await source.GetSprintsAsync([.. options.Value.Sprints], token);

            return new([.. sprints.Select(sprint => sprint.OpenFirst())], clock.GetUtcNow().UtcDateTime, null);
        }
        catch (ExternalSourceException exception)
        {
            return before with { Error = exception.Message };
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            return before with { Error = "Azure DevOps took too long to answer." };
        }
    }

    private async Task<bool> IsOwnLinkedProjectAsync(int projectId, CancellationToken token)
    {
        if (!GetIsLinked(projectId)) return false;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        return await context.Projects.OwnedBy(currentUser.GetId()).AnyAsync(project => project.Id == projectId, token);
    }
}