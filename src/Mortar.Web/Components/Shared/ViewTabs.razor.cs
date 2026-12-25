namespace Mortar.Web.Components.Shared;

/// <summary>
/// The top row of the cards page, with everything that is done to a view there. It changes views through
/// <see cref="ViewService"/> only: the page hears of the change from <see cref="ChangeNotifier"/> and hands over the new ones.
/// The page gives it the shown view's id as its key, so a box left open does not follow to another view.
/// </summary>
public partial class ViewTabs(ViewService viewService, NavigationManager navigation) : CancellableComponent
{
    // One name box serves both "New view" and "Rename": only one of them is open at a time.
    private NameBoxUse? _nameBox;
    private bool _isConfirmingDelete;

    [CascadingParameter(Name = ReadOnlyUser.CascadeName)]
    private bool IsReadOnly { get; set; }

    private enum NameBoxUse
    {
        Add,
        Rename
    }

    [Parameter, EditorRequired]
    public required List<View> Views { get; set; }

    /// <summary>
    /// The view whose cards are shown; without one, every project's.
    /// </summary>
    [Parameter]
    public View? View { get; set; }

    /// <summary>
    /// The projects a view's own are picked from.
    /// </summary>
    [Parameter, EditorRequired]
    public required List<ProjectSummary> Projects { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    private void ShowNameBox(NameBoxUse? use) => _nameBox = use;

    private async Task AddAsync(string name)
    {
        var view = await viewService.CreateAsync(name);
        ShowNameBox(null);

        // Whoever went to another page in the meantime stays there.
        if (DisposalToken.IsCancellationRequested) return;

        navigation.NavigateTo($"cards/{view.Id}");
    }

    private async Task RenameAsync(string name)
    {
        if (View is null) return;

        await viewService.RenameAsync(View.Id, name);
        ShowNameBox(null);
    }

    // The view is gone after this, and the page leaves for all the cards.
    private async Task DeleteAsync()
    {
        if (View is null) return;

        await viewService.DeleteAsync(View.Id);
    }

    private async Task ToggleProjectAsync(ProjectSummary project, bool isIn)
    {
        if (View is null) return;

        await viewService.SetProjectAsync(View.Id, project.Id, !isIn);
    }
}