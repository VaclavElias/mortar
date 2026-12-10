namespace Mortar.Web.Components.Shared;

/// <summary>
/// The top row of a project's page, with its rename and its delete. It changes the project through
/// <see cref="ProjectService"/> only: the page hears of the change from <see cref="ChangeNotifier"/> and hands over the new one.
/// The page gives it the project's id as its key, so a box left open does not follow to another project.
/// </summary>
public partial class ProjectHeader(ProjectService projectService) : CancellableComponent
{
    private bool _isRenaming;
    private bool _isConfirmingDelete;
    private string _newName = "";

    [Parameter, EditorRequired]
    public required Project Project { get; set; }

    /// <summary>
    /// The user's views, for the project's menu.
    /// </summary>
    [Parameter, EditorRequired]
    public required List<View> Views { get; set; }

    // The box starts with the name as it is now.
    private void ShowRename(bool isOpen)
    {
        _newName = Project.Name;
        _isRenaming = isOpen;
    }

    private async Task RenameAsync()
    {
        if (string.IsNullOrWhiteSpace(_newName)) return;

        await projectService.RenameAsync(Project.Id, _newName, DisposalToken);
        ShowRename(false);
    }

    // The project is gone after this, and the page leaves for the inbox.
    private Task DeleteAsync() => projectService.DeleteAsync(Project.Id, DisposalToken);
}