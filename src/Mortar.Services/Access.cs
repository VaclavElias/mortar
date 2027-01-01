namespace Mortar.Services;

/// <summary>
/// Who may see and who may change what, in one place: a project is its owner's and its members', an item is
/// seen through a project that holds it, a subtask through its parent, and a label through its project. Every query of a service starts
/// from one of these, so none reaches a row the signed-in user has no access to.
/// </summary>
internal static class Access
{
    /// <summary>
    /// The projects the user owns or is a member of.
    /// </summary>
    internal static IQueryable<Project> VisibleTo(this IQueryable<Project> projects, int userId) =>
        projects.Where(project => project.OwnerId == userId || project.Members.Any(member => member.UserId == userId));

    /// <summary>
    /// The projects the user owns or is an editor of.
    /// </summary>
    internal static IQueryable<Project> EditableBy(this IQueryable<Project> projects, int userId) =>
        projects.Where(project => project.OwnerId == userId || project.Members.Any(member => member.UserId == userId && member.Role == ProjectRole.Editor));

    /// <summary>
    /// The projects the user owns, without the inbox: what only an owner does, a rename or an invitation,
    /// is never done to the inbox.
    /// </summary>
    internal static IQueryable<Project> OwnedBy(this IQueryable<Project> projects, int userId) =>
        projects.Where(project => project.OwnerId == userId && !project.IsInbox);

    /// <summary>
    /// Loads with each project the user's own membership, which <see cref="RoleOf"/> reads.
    /// </summary>
    internal static IQueryable<Project> WithMembershipOf(this IQueryable<Project> projects, int userId) =>
        projects.Include(project => project.Members.Where(member => member.UserId == userId));

    /// <summary>
    /// What the user is in a project that the user sees. The project must have been loaded with the user's own
    /// membership: the owner is the owner, a member has the member's role, and with no membership loaded the
    /// answer is the least role.
    /// </summary>
    internal static ProjectRole RoleOf(this Project project, int userId) =>
        project.OwnerId == userId
            ? ProjectRole.Owner
            : project.Members.Find(member => member.UserId == userId)?.Role ?? ProjectRole.Viewer;

    /// <summary>
    /// The user's own items and those in a project the user is a member of, and the subtasks of all those:
    /// a subtask is in no project and is seen by whoever sees its parent.
    /// </summary>
    internal static IQueryable<Item> VisibleTo(this IQueryable<Item> items, int userId) =>
        items.Where(item => item.OwnerId == userId
            || item.Placements.Any(placement => placement.Project!.Members.Any(member => member.UserId == userId))
            || item.Parent!.Placements.Any(placement => placement.Project!.Members.Any(member => member.UserId == userId)));

    /// <summary>
    /// The user's own items and those in a project the user is an editor of, and the subtasks of all those:
    /// a subtask is changed by whoever changes its parent.
    /// </summary>
    internal static IQueryable<Item> EditableBy(this IQueryable<Item> items, int userId) =>
        items.Where(item => item.OwnerId == userId
            || item.Placements.Any(placement => placement.Project!.Members.Any(member => member.UserId == userId && member.Role == ProjectRole.Editor))
            || item.Parent!.Placements.Any(placement => placement.Project!.Members.Any(member => member.UserId == userId && member.Role == ProjectRole.Editor)));

    /// <summary>
    /// The items that are no subtasks: what a list, a count, a search or an export is made of, and what has
    /// places. A subtask shows under its parent alone.
    /// </summary>
    internal static IQueryable<Item> OfTheirOwn(this IQueryable<Item> items) =>
        items.Where(item => item.ParentId == null);

    /// <summary>
    /// The user's own items: what only its owner does to an item, deleting it for good or taking it out as a
    /// file, starts here.
    /// </summary>
    internal static IQueryable<Item> OwnedBy(this IQueryable<Item> items, int userId) =>
        items.Where(item => item.OwnerId == userId);

    /// <summary>
    /// The items in a project, which must be one the user has access to: an item a member sees can also be
    /// in a project of its owner's that the member does not see.
    /// </summary>
    internal static IQueryable<Item> InProject(this IQueryable<Item> items, int projectId, int userId) =>
        items.Where(item => item.Placements.Any(placement => placement.ProjectId == projectId
            && (placement.OwnerId == userId || placement.Project!.Members.Any(member => member.UserId == userId))));

    /// <summary>
    /// The items that carry a label of the given name from a project the user has access to.
    /// </summary>
    internal static IQueryable<Item> WithLabelNamed(this IQueryable<Item> items, string labelName, int userId) =>
        items.Where(item => item.Placements.Any(placement => placement.Labels.Any(use => use.Label!.Name == labelName)
            && (placement.OwnerId == userId || placement.Project!.Members.Any(member => member.UserId == userId))));

    /// <summary>
    /// The items in a project the user has access to whose name is this one with a dash for each space,
    /// as <see cref="SearchQuery"/> writes it.
    /// </summary>
    internal static IQueryable<Item> InProjectWritten(this IQueryable<Item> items, string projectName, int userId) =>
        items.Where(item => item.Placements.Any(placement => !placement.Project!.IsInbox && placement.Project.Name.Replace(" ", "-") == projectName
            && (placement.OwnerId == userId || placement.Project.Members.Any(member => member.UserId == userId))));

    /// <summary>
    /// The items that carry a label from a project the user has access to whose name is this one with a dash
    /// for each space, as <see cref="SearchQuery"/> writes it.
    /// </summary>
    internal static IQueryable<Item> WithLabelWritten(this IQueryable<Item> items, string labelName, int userId) =>
        items.Where(item => item.Placements.Any(placement => placement.Labels.Any(use => use.Label!.Name.Replace(" ", "-") == labelName)
            && (placement.OwnerId == userId || placement.Project!.Members.Any(member => member.UserId == userId))));

    /// <summary>
    /// The items in the user's own inbox.
    /// </summary>
    internal static IQueryable<Item> InInboxOf(this IQueryable<Item> items, int userId) =>
        items.Where(item => item.OwnerId == userId && item.Placements.Any(placement => placement.Project!.IsInbox));

    /// <summary>
    /// The items the user starred. A star is the user's own, so this says nothing of access: start from
    /// <see cref="VisibleTo(IQueryable{Item}, int)"/>.
    /// </summary>
    internal static IQueryable<Item> StarredBy(this IQueryable<Item> items, int userId) =>
        items.Where(item => item.Stars.Any(star => star.UserId == userId));

    /// <summary>
    /// The user's stars on items the user does not see any more, as after leaving a project.
    /// </summary>
    internal static IQueryable<ItemStar> OutOfSightOf(this IQueryable<ItemStar> stars, int userId) =>
        stars.Where(star => star.UserId == userId
            && star.Item!.OwnerId != userId
            && !star.Item.Placements.Any(placement => placement.Project!.Members.Any(member => member.UserId == userId)));

    /// <summary>
    /// Loads an item's places as the user sees them, each with its project and the labels put on the item there:
    /// a member gets the places in the shared projects, and nothing of the owner's other projects. Each project
    /// comes with the user's own membership, and the item with the user's own star and with its subtasks in
    /// their order: what <see cref="Summaries"/> makes an <see cref="ItemSummary"/> from. Whoever must count
    /// every place of an item does not ask this.
    /// </summary>
    internal static IQueryable<Item> WithPlacesFor(this IQueryable<Item> items, int userId) =>
        items
            .Include(item => item.Placements.Where(placement => placement.OwnerId == userId || placement.Project!.Members.Any(member => member.UserId == userId)))
            .ThenInclude(placement => placement.Project!)
            .ThenInclude(project => project.Members.Where(member => member.UserId == userId))
            .Include(item => item.Placements)
            .ThenInclude(placement => placement.Labels)
            .ThenInclude(use => use.Label)
            .Include(item => item.Stars.Where(star => star.UserId == userId))
            .Include(item => item.Subtasks.OrderBy(subtask => subtask.Position).ThenBy(subtask => subtask.Id))
            .AsSplitQuery();

    /// <summary>
    /// The labels of the projects the user owns or is a member of.
    /// </summary>
    internal static IQueryable<Label> VisibleTo(this IQueryable<Label> labels, int userId) =>
        labels.Where(label => label.Project!.OwnerId == userId || label.Project.Members.Any(member => member.UserId == userId));

    /// <summary>
    /// The labels of the projects the user owns or is an editor of.
    /// </summary>
    internal static IQueryable<Label> EditableBy(this IQueryable<Label> labels, int userId) =>
        labels.Where(label => label.Project!.OwnerId == userId
            || label.Project.Members.Any(member => member.UserId == userId && member.Role == ProjectRole.Editor));
}