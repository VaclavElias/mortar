namespace Mortar.Services;

/// <summary>
/// Changes where items are and which labels they carry there, for the signed-in user: an item is put in a
/// project of its owner's, taken out of one or moved, and a label of one of its projects is put on it or taken
/// off. The rules of an item's places are <see cref="ItemPlaces"/>. Every change starts from <see cref="Access"/>,
/// says how it ended (<see cref="ChangeOutcome"/>) and is announced as <see cref="DataChange.Items"/>, with the
/// items it was asked for, when something was stored. Two changes that meet are both made, the later one to what is stored by then: an item
/// or a label given twice is there once, and nothing is refused with a question.
/// </summary>
public class ItemPlacementService(IDbContextFactory<MortarDbContext> contextFactory, CurrentUser currentUser, ChangeNotifier changes, TimeProvider timeProvider)
{
    // A change that finds its item written since it read it, or its write refused by the database, reads again:
    // it writes this often at most.
    private const int MaxWrites = 3;

    /// <summary>
    /// Adds items to another project of their owner's that the user may change, which takes them out of the inbox,
    /// and says how many it added and how many it passed over. An item of another owner than the project's is
    /// passed over: an item stays among its owner's projects.
    /// </summary>
    public Task<ItemsChangeResult> AddToProjectAsync(IReadOnlyCollection<int> itemIds, int projectId, CancellationToken token = default) =>
        ChangeAsync(itemIds, projectId, (placedIn, projects) =>
        {
            if (!projects.Exists(project => project.Id == projectId && !project.IsInbox)) return false;

            placedIn.Add(projectId);

            return true;
        }, token);

    /// <summary>
    /// Puts an item in a project, as <see cref="AddToProjectAsync"/> does, or takes it out of one.
    /// An item left with no project goes back to its owner's inbox.
    /// </summary>
    public async Task<ChangeOutcome> SetInProjectAsync(int itemId, int projectId, bool isIn, CancellationToken token = default)
    {
        if (isIn) return (await AddToProjectAsync([itemId], projectId, token)).Outcome;

        var result = await ChangeAsync([itemId], null, (placedIn, projects) =>
        {
            if (!projects.Exists(project => project.Id == projectId && !project.IsInbox)) return false;

            placedIn.Remove(projectId);

            return true;
        }, token);

        return result.Outcome;
    }

    /// <summary>
    /// Moves an item from one project to another. Moving it to the inbox only takes it out of the first project:
    /// it shows in the inbox when no other project holds it. An item that has left the first project meanwhile
    /// stays where it is.
    /// </summary>
    public async Task<ChangeOutcome> MoveToProjectAsync(int itemId, int fromProjectId, int toProjectId, CancellationToken token = default)
    {
        var result = await ChangeAsync([itemId], toProjectId, (placedIn, projects) =>
        {
            var hasBoth = projects.Exists(project => project.Id == toProjectId) && projects.Exists(project => project.Id == fromProjectId);

            if (!hasBoth) return false;

            // Taken out of the first project only when it was there, and then put in the second. An inbox it is
            // moved to is no place for it while another project holds it, which the inbox rule sees to.
            if (placedIn.Remove(fromProjectId))
            {
                placedIn.Add(toProjectId);
            }

            return true;
        }, token);

        return result.Outcome;
    }

    /// <summary>
    /// Puts a label on an item or takes it off. Only a label of one of the item's own projects goes on, there,
    /// and only in a project the user may change.
    /// </summary>
    public Task<ChangeOutcome> SetLabelAsync(int itemId, int labelId, bool isOn, CancellationToken token = default) =>
        ChangeLabelsAsync(itemId, async (context, item, places) =>
        {
            var on = item.Placements.SelectMany(placement => placement.Labels).FirstOrDefault(use => use.LabelId == labelId);

            if ((on is not null) == isOn) return false;

            // A label is one project's, and that project says where on the item it goes.
            var projectId = on?.ProjectId ?? await context.Labels.Where(label => label.Id == labelId).Select(label => (int?)label.ProjectId).SingleOrDefaultAsync(token);

            if (places.Find(place => place.ProjectId == projectId) is not { } placement) return null;

            if (on is null)
            {
                placement.Labels.Add(new ItemProjectLabel { LabelId = labelId });
            }
            else
            {
                context.ItemProjectLabels.Remove(on);
            }

            return true;
        }, token);

    /// <summary>
    /// Puts the label of a name on an item, as a label dragged from the sidebar asks: the sidebar lists names,
    /// and a label belongs to one project. With a project, which must be one of the item's, that project's label
    /// goes on; without one, the label of every project of the item that has one of that name. Where none has,
    /// the label is made, with the given colour, in the project or else in the first of the item's projects.
    /// </summary>
    public Task<ChangeOutcome> AddLabelByNameAsync(int itemId, string labelName, Colour colour, int? projectId = null, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(labelName);

        return ChangeLabelsAsync(itemId, async (context, _, places) =>
        {
            var projectIds = places.Select(place => place.ProjectId).Where(id => projectId is null || id == projectId).ToList();

            if (projectIds.Count == 0) return null;

            // Compared by the database, so a name it holds equal to the dragged one is that label.
            var labels = await context.Labels.Where(label => projectIds.Contains(label.ProjectId) && label.Name == labelName).ToListAsync(token);

            if (labels.Count == 0)
            {
                labels.Add(new Label { ProjectId = projectIds[0], Name = labelName.Trim(), Colour = colour });
            }

            var isChanged = false;

            foreach (var label in labels)
            {
                var placement = places.Single(place => place.ProjectId == label.ProjectId);

                if (label.Id != 0 && placement.Labels.Exists(use => use.LabelId == label.Id)) continue;

                placement.Labels.Add(new ItemProjectLabel { Label = label });
                isChanged = true;
            }

            return isChanged;
        }, token);
    }

    // Makes a change to where each item is and stores it for those it made a difference to. The change is handed
    // the ids of the projects that hold an item, to add to and to take from, and the projects it may work with:
    // those of the item's owner that the user may change, so an item never leaves its owner's projects. It says
    // whether it fits the item at all: an item it does not fit is passed over, as one is that is gone or not the
    // user's to change, without an error: the list is simply out of date.
    private async Task<ItemsChangeResult> ChangeAsync(IReadOnlyCollection<int> itemIds, int? addedToId, Func<HashSet<int>, List<Project>, bool> change, CancellationToken token)
    {
        if (currentUser.GetIdForWriting() is not { } userId) return new ItemsChangeResult(ChangeOutcome.ReadOnly);

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var left = itemIds.Distinct().Order().ToList();
        var (changed, passedOver) = (0, 0);

        // An item that somebody wrote between this change's read and its write is read again, with every place it
        // has by then, and the change is made to that.
        for (var writes = 0; left.Count > 0 && writes < MaxWrites; writes++)
        {
            var written = await ChangeOnceAsync(context, new PlaceChange(userId, left, addedToId, change), token);

            changed += written.Changed;
            passedOver += written.PassedOver;
            left = written.NotWritten;
        }

        // The counts of the projects the items left and came to, and the inbox's, are not right any more.
        if (changed > 0) changes.Notify(new ChangeNotice(DataChange.Items) { ItemIds = itemIds });

        return ItemsChangeResult.Of(changed, passedOver + left.Count);
    }

    // One go at a change of places, in one transaction: what could be stored is, and the items that were written
    // by somebody else meanwhile are handed back to be read again.
    private async Task<PlacesWritten> ChangeOnceAsync(MortarDbContext context, PlaceChange change, CancellationToken token)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(token);

        // The project that items are added to is read locked before anything else is read: it is not deleted
        // until this is stored, and a deletion that came first is over, so that the project is not found below.
        if (change.AddedToId is { } addedToId)
        {
            await context.LockedProject(addedToId).Select(project => project.Id).ToListAsync(token);
        }

        // Every place of an item is read, in whichever project: the inbox rule counts those the user does not see too.
        var items = await context.Items.AsNoTracking()
            .EditableBy(change.UserId)
            .OfTheirOwn()
            .Where(item => change.ItemIds.Contains(item.Id))
            .OrderBy(item => item.Id)
            .Select(item => new StoredPlaces(item.Id, item.OwnerId, item.Version, item.Placements.Select(placement => placement.ProjectId).ToList()))
            .ToListAsync(token);

        var (changed, passedOver, notWritten) = (0, change.ItemIds.Count - items.Count, new List<int>());

        if (items.Count == 0) return new PlacesWritten(changed, passedOver, notWritten);

        // In a shared project the items are its owner's, so the projects and the inbox are looked up per owner.
        var ownerIds = items.Select(item => item.OwnerId).Distinct().ToList();
        var projects = await context.Projects.AsNoTracking().EditableBy(change.UserId).Where(project => ownerIds.Contains(project.OwnerId)).ToListAsync(token);
        var inboxIds = await context.Projects.Where(project => project.IsInbox && ownerIds.Contains(project.OwnerId)).ToDictionaryAsync(project => project.OwnerId, project => project.Id, token);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        foreach (var item in items)
        {
            var placedIn = item.ProjectIds.ToHashSet();

            if (!change.Change(placedIn, projects.FindAll(project => project.OwnerId == item.OwnerId)))
            {
                passedOver++;
                continue;
            }

            ItemPlaces.KeepInboxRule(placedIn, inboxIds[item.OwnerId]);

            // An item that is where it was is not written, and keeps the time of its last change.
            if (placedIn.SetEquals(item.ProjectIds)) continue;

            if (await WriteAsync(context, item, placedIn, now, token))
            {
                changed++;
            }
            else
            {
                notWritten.Add(item.Id);
            }
        }

        await context.SaveChangesAsync(token);
        await transaction.CommitAsync(token);

        return new PlacesWritten(changed, passedOver, notWritten);
    }

    // Writes an item's places as they are to be, and says whether it did. The item's own row is written first,
    // and only while it has the version that was read with its places: taking a place away writes nothing to the
    // item by itself, so without this two people who each take it out of one of its last two projects would
    // leave it in none. A label of a project the item leaves goes with the place, by the database's key.
    private static async Task<bool> WriteAsync(MortarDbContext context, StoredPlaces item, HashSet<int> placedIn, DateTime now, CancellationToken token)
    {
        var written = await context.Items
            .Where(stored => stored.Id == item.Id && stored.Version == item.Version)
            .ExecuteUpdateAsync(setters => setters.SetProperty(stored => stored.UpdatedAt, now), token);

        if (written == 0) return false;

        var leftIds = item.ProjectIds.FindAll(projectId => !placedIn.Contains(projectId));

        if (leftIds.Count > 0)
        {
            await context.ItemProjects.Where(placement => placement.ItemId == item.Id && leftIds.Contains(placement.ProjectId)).ExecuteDeleteAsync(token);
        }

        context.ItemProjects.AddRange(placedIn.Except(item.ProjectIds).Select(projectId => new ItemProject { ItemId = item.Id, ProjectId = projectId, OwnerId = item.OwnerId }));

        return true;
    }

    // Makes a change to the labels on an item the user may change and stores it. The change is handed the item
    // with its places as the user sees them, and of those the ones in a project the user may change, lowest
    // project first: a label goes on or comes off there alone. It says whether it changed anything, or null when
    // what it names is gone or not the user's to change.
    // A write the database refuses is made again from the start: the same label was put on in another window at
    // that moment, or the label, the project or the item went, and what is stored by then says which.
    private async Task<ChangeOutcome> ChangeLabelsAsync(int itemId, Func<MortarDbContext, Item, List<ItemProject>, Task<bool?>> change, CancellationToken token)
    {
        if (currentUser.GetIdForWriting() is not { } userId) return ChangeOutcome.ReadOnly;

        for (var writes = 1; ; writes++)
        {
            await using var context = await contextFactory.CreateDbContextAsync(token);

            var item = await context.Items.EditableBy(userId).WithPlacesFor(userId).SingleOrDefaultAsync(item => item.Id == itemId, token);

            if (item is null) return ChangeOutcome.Unavailable;

            var places = item.Placements.Where(placement => placement.Project?.RoleOf(userId) >= ProjectRole.Editor).OrderBy(placement => placement.ProjectId).ToList();
            var isChanged = await change(context, item, places);

            if (isChanged is not true) return isChanged is null ? ChangeOutcome.Unavailable : ChangeOutcome.Unchanged;

            item.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;

            try
            {
                await context.SaveChangesAsync(token);
            }
            catch (DbUpdateException) when (writes < MaxWrites)
            {
                continue;
            }

            changes.Notify(new ChangeNotice(DataChange.Items) { ItemIds = [itemId] });

            return ChangeOutcome.Saved;
        }
    }

    // What a change of places is made of: who makes it, to which items, the project it adds them to, if it adds, and the change itself.
    private sealed record PlaceChange(int UserId, List<int> ItemIds, int? AddedToId, Func<HashSet<int>, List<Project>, bool> Change);

    // An item as a change of places read it: its owner, the version of its row and the projects that hold it.
    private sealed record StoredPlaces(int Id, int OwnerId, byte[] Version, List<int> ProjectIds);

    // What one go at a change of places came to, with the items that have to be read again.
    private sealed record PlacesWritten(int Changed, int PassedOver, List<int> NotWritten);
}