namespace Mortar.Services;

/// <summary>
/// Who may see and who may change what, in one place: a project is its owner's and its members', an item is
/// seen through a project that holds it, and a label through its project. Every query of a service starts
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
    /// Loads with each project the user's own membership, which <see cref="SetRoles(IEnumerable{Project}, int)"/> reads.
    /// </summary>
    internal static IQueryable<Project> WithMembershipOf(this IQueryable<Project> projects, int userId) =>
        projects.Include(project => project.Members.Where(member => member.UserId == userId));

    /// <summary>
    /// The user's own items and those in a project the user is a member of.
    /// </summary>
    internal static IQueryable<Item> VisibleTo(this IQueryable<Item> items, int userId) =>
        items.Where(item => item.OwnerId == userId || item.Projects.Any(project => project.Members.Any(member => member.UserId == userId)));

    /// <summary>
    /// The user's own items and those in a project the user is an editor of.
    /// </summary>
    internal static IQueryable<Item> EditableBy(this IQueryable<Item> items, int userId) =>
        items.Where(item => item.OwnerId == userId
            || item.Projects.Any(project => project.Members.Any(member => member.UserId == userId && member.Role == ProjectRole.Editor)));

    /// <summary>
    /// The items in a project, which must be one the user has access to: an item a member sees can also be
    /// in a project of its owner's that the member does not see.
    /// </summary>
    internal static IQueryable<Item> InProject(this IQueryable<Item> items, int projectId, int userId) =>
        items.Where(item => item.Projects.Any(project => project.Id == projectId
            && (project.OwnerId == userId || project.Members.Any(member => member.UserId == userId))));

    /// <summary>
    /// The items that carry a label of the given name from a project the user has access to.
    /// </summary>
    internal static IQueryable<Item> WithLabelNamed(this IQueryable<Item> items, string labelName, int userId) =>
        items.Where(item => item.Labels.Any(label => label.Name == labelName
            && (label.Project!.OwnerId == userId || label.Project.Members.Any(member => member.UserId == userId))));

    /// <summary>
    /// The items in a project the user has access to whose name is this one with a dash for each space,
    /// as <see cref="SearchQuery"/> writes it.
    /// </summary>
    internal static IQueryable<Item> InProjectWritten(this IQueryable<Item> items, string projectName, int userId) =>
        items.Where(item => item.Projects.Any(project => !project.IsInbox && project.Name.Replace(" ", "-") == projectName
            && (project.OwnerId == userId || project.Members.Any(member => member.UserId == userId))));

    /// <summary>
    /// The items that carry a label from a project the user has access to whose name is this one with a dash
    /// for each space, as <see cref="SearchQuery"/> writes it.
    /// </summary>
    internal static IQueryable<Item> WithLabelWritten(this IQueryable<Item> items, string labelName, int userId) =>
        items.Where(item => item.Labels.Any(label => label.Name.Replace(" ", "-") == labelName
            && (label.Project!.OwnerId == userId || label.Project.Members.Any(member => member.UserId == userId))));

    /// <summary>
    /// The items in the user's own inbox.
    /// </summary>
    internal static IQueryable<Item> InInboxOf(this IQueryable<Item> items, int userId) =>
        items.Where(item => item.OwnerId == userId && item.Projects.Any(project => project.IsInbox));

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
            && !star.Item.Projects.Any(project => project.Members.Any(member => member.UserId == userId)));

    /// <summary>
    /// Loads an item's projects and labels as the user sees them: a member gets the shared projects and their labels,
    /// and nothing of the owner's other projects. Each project comes with the user's own membership, and the item
    /// with the user's own star, which <see cref="Item.IsStarred"/> reads.
    /// </summary>
    internal static IQueryable<Item> WithProjectsAndLabelsFor(this IQueryable<Item> items, int userId) =>
        items
            .Include(item => item.Projects.Where(project => project.OwnerId == userId || project.Members.Any(member => member.UserId == userId)))
            .ThenInclude(project => project.Members.Where(member => member.UserId == userId))
            .Include(item => item.Labels.Where(label => label.Project!.OwnerId == userId || label.Project.Members.Any(member => member.UserId == userId)))
            .Include(item => item.Stars.Where(star => star.UserId == userId))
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

    /// <summary>
    /// Says on each project what the user may do in it. The projects must have been loaded with the user's own membership.
    /// </summary>
    internal static void SetRoles(IEnumerable<Project> projects, int userId)
    {
        foreach (var project in projects)
        {
            project.Role = project.OwnerId == userId
                ? ProjectRole.Owner
                : project.Members.Find(member => member.UserId == userId)?.Role ?? ProjectRole.Viewer;
        }
    }

    internal static void SetRoles(IEnumerable<Item> items, int userId) => SetRoles(items.SelectMany(item => item.Projects), userId);

    /// <summary>
    /// The project's place among the user's cards: the owner's own, or the member's.
    /// </summary>
    internal static int PositionFor(Project project, int userId) =>
        project.OwnerId == userId ? project.Position : project.Members.Find(member => member.UserId == userId)?.Position ?? 0;

    /// <summary>
    /// The place after the last of the user's cards, the user's own projects and those shared with the user alike,
    /// for a project that is new to the user.
    /// </summary>
    internal static async Task<int> NextPositionAsync(MortarDbContext context, int userId, CancellationToken token)
    {
        var lastOwn = await context.Projects
            .OwnedBy(userId)
            .MaxAsync(project => (int?)project.Position, token) ?? 0;

        var lastShared = await context.ProjectMembers
            .Where(member => member.UserId == userId)
            .MaxAsync(member => (int?)member.Position, token) ?? 0;

        return Math.Max(lastOwn, lastShared) + 1;
    }

    /// <summary>
    /// Gives the project its place among the user's cards, which a member keeps on the membership.
    /// </summary>
    internal static void SetPosition(Project project, int userId, int position)
    {
        if (project.OwnerId == userId)
        {
            project.Position = position;
        }
        else if (project.Members.Find(member => member.UserId == userId) is { } membership)
        {
            membership.Position = position;
        }
    }
}