namespace Mortar.Domain;

/// <summary>
/// What a user may do in a project, from least to most. A member is an editor or a viewer; the owner is
/// <see cref="Project.OwnerId"/> and is never stored as a member.
/// </summary>
public enum ProjectRole
{
    /// <summary>
    /// Reads the project's items and labels.
    /// </summary>
    Viewer,

    /// <summary>
    /// Adds and changes the project's items and labels.
    /// </summary>
    Editor,

    /// <summary>
    /// An editor who also renames, colours and deletes the project.
    /// </summary>
    Owner
}