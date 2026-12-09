namespace Mortar.Web.Components.Shared;

/// <summary>
/// The menu of a project, the same on its page and in the sidebar. It colours the project and puts it in views
/// itself; renaming and deleting need room of their own, so it hands those to whoever shows it.
/// </summary>
public partial class ProjectMenu(ProjectService projectService, ViewService viewService) : CancellableComponent
{
    [Parameter, EditorRequired]
    public required Project Project { get; set; }

    /// <summary>
    /// The user's views, each with its projects, for the ticks under "In views".
    /// </summary>
    [Parameter, EditorRequired]
    public required List<View> Views { get; set; }

    [Parameter]
    public EventCallback OnRename { get; set; }

    [Parameter]
    public EventCallback OnDelete { get; set; }

    private bool IsOwner => Project.Role == ProjectRole.Owner;

    // Both services raise Changed, and whoever shows the menu reloads the project and the views from that.
    private Task SetColourAsync(Colour? colour) => projectService.SetColourAsync(Project.Id, colour, DisposalToken);

    private Task ToggleViewAsync(View view, bool isIn) => viewService.SetProjectAsync(view.Id, Project.Id, !isIn, DisposalToken);
}