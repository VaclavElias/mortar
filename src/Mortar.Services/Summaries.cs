namespace Mortar.Services;

/// <summary>
/// Makes the read models a page is handed (<see cref="ProjectSummary"/>, <see cref="ItemSummary"/>) from
/// entities that were loaded for one user. What that user is and may do is worked out here and said outright,
/// so that no entity has to carry it.
/// </summary>
internal static class Summaries
{
    /// <summary>
    /// The project as the user sees it. It must have been loaded with the user's own membership
    /// (<see cref="Access.WithMembershipOf"/>).
    /// </summary>
    internal static ProjectSummary ToSummary(this Project project, int userId) => new()
    {
        Id = project.Id,
        OwnerId = project.OwnerId,
        Name = project.Name,
        IsInbox = project.IsInbox,
        Colour = project.Colour,
        Role = project.RoleOf(userId)
    };

    /// <summary>
    /// The item as the user sees it. It must have been loaded with its places as that user sees them
    /// (<see cref="Access.WithPlacesFor"/>): a place that came without its project, or a label without its
    /// label, is not shown.
    /// </summary>
    internal static ItemSummary ToSummary(this Item item, int userId)
    {
        var projects = item.Placements.Select(placement => placement.Project).OfType<Project>().Select(project => project.ToSummary(userId)).ToList();

        return new ItemSummary
        {
            Id = item.Id,
            OwnerId = item.OwnerId,
            Title = item.Title,
            Body = item.Body,
            IsDone = item.DoneAt is not null,
            ArchivedAt = item.ArchivedAt,
            IsStarred = item.Stars.Exists(star => star.UserId == userId),
            CanChange = item.OwnerId == userId || projects.Exists(project => project.CanEdit),
            CanDelete = item.OwnerId == userId,
            CreatedAt = item.CreatedAt,
            Subtasks = item.Subtasks.ConvertAll(subtask => new Subtask(subtask.Id, subtask.Title, subtask.DoneAt is not null)),
            Projects = projects,
            Labels = item.Placements
                .SelectMany(placement => placement.Labels)
                .Select(use => use.Label)
                .OfType<Label>()
                .OrderBy(label => label.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(label => label.Id)
                .Select(label => new ItemLabel(label.Id, label.ProjectId, label.Name, label.Colour))
                .ToList()
        };
    }
}