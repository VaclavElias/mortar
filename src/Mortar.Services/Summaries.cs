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
    /// The item as the user sees it. It must have been loaded with its projects and labels as that user sees
    /// them (<see cref="Access.WithProjectsAndLabelsFor"/>).
    /// </summary>
    internal static ItemSummary ToSummary(this Item item, int userId)
    {
        var projects = item.Projects.ConvertAll(project => project.ToSummary(userId));

        return new ItemSummary
        {
            Id = item.Id,
            OwnerId = item.OwnerId,
            Title = item.Title,
            Body = item.Body,
            IsDone = item.IsDone,
            IsArchived = item.IsArchived,
            IsStarred = item.Stars.Exists(star => star.UserId == userId),
            CanChange = item.OwnerId == userId || projects.Exists(project => project.CanEdit),
            CreatedAt = item.CreatedAt,
            Projects = projects,
            Labels = item.Labels
                .OrderBy(label => label.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(label => label.Id)
                .Select(label => new ItemLabel(label.Id, label.ProjectId, label.Name, label.Colour))
                .ToList()
        };
    }
}