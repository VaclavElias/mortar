namespace Mortar.Services;

/// <summary>
/// The rules of where an item is, in their one place. An item is in its owner's projects alone; one that any
/// other project holds is not in the inbox, and one that no project holds is; a label is on an item in the
/// project the label belongs to. The database keeps the first and the last by its keys. The inbox is kept here:
/// for an item that is captured, imported or the demo's, for one that changes places
/// (<see cref="ItemPlacementService"/>), and for the items of a project that is deleted.
/// </summary>
internal static class ItemPlaces
{
    /// <summary>
    /// The inbox rule, applied to the projects that are to hold an item: the inbox is none of them while another
    /// project is, and the only one when no other is.
    /// </summary>
    internal static void KeepInboxRule<T>(ICollection<T> projects, T inbox)
    {
        projects.Remove(inbox);

        if (projects.Count == 0) projects.Add(inbox);
    }

    /// <summary>
    /// Gives a new item its one place, in the inbox or in another project.
    /// </summary>
    internal static void Place(Item item, Project project) => item.Placements.Add(new ItemProject { Project = project });

    /// <summary>
    /// Gives a new item its places in the projects named for it, or in the inbox when none is, and returns the
    /// projects that hold it.
    /// </summary>
    internal static List<Project> Place(Item item, IEnumerable<Project> projects, Project inbox)
    {
        var places = projects.Distinct().ToList();
        KeepInboxRule(places, inbox);

        foreach (var project in places)
        {
            Place(item, project);
        }

        return places;
    }

    /// <summary>
    /// Puts a label on a new item in the label's project, which must be one that holds the item.
    /// </summary>
    internal static void PutOn(Item item, Project project, Label label) =>
        item.Placements.Single(placement => placement.Project == project).Labels.Add(new ItemProjectLabel { Label = label });

    /// <summary>
    /// Sees to the items of a project that is about to be deleted, in the transaction of whoever deletes it and
    /// after the project was read locked (<see cref="MortarDbContext.LockedProject"/>): an item that no other
    /// project holds gets its place in its owner's inbox. The caller saves and deletes the project, and the
    /// places in it, with their labels, go with it.
    /// </summary>
    /// <remarks>
    /// Every item of the project is written first. A change of an item's places writes the item's row under the
    /// version it read, so none comes between the look at the places here and the deletion: one that was under
    /// way is waited for, and one that comes later finds the version changed and reads again.
    /// </remarks>
    internal static async Task MoveOutAsync(MortarDbContext context, Project project, DateTime now, CancellationToken token)
    {
        await context.Items
            .Where(item => item.Placements.Any(placement => placement.ProjectId == project.Id))
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.UpdatedAt, now), token);

        var inboxId = await context.Projects
            .Where(inbox => inbox.IsInbox && inbox.OwnerId == project.OwnerId)
            .Select(inbox => inbox.Id)
            .SingleAsync(token);

        // Every place of an item counts, in whichever project: this is the owner's deletion, and the owner sees them all.
        var heldHereAlone = await context.ItemProjects
            .Where(placement => placement.ProjectId == project.Id && placement.Item!.Placements.Count == 1)
            .Select(placement => placement.ItemId)
            .ToListAsync(token);

        context.ItemProjects.AddRange(heldHereAlone.Select(itemId => new ItemProject { ItemId = itemId, ProjectId = inboxId, OwnerId = project.OwnerId }));
    }
}