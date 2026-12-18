using Microsoft.AspNetCore.Components.Web;

namespace Mortar.Web.Components.Shared;

/// <summary>
/// The labels of one project, or of the inbox, above its list of items: the chips that filter the list
/// and the box that edits the labels. Whoever shows it reloads the labels when <see cref="ChangeNotifier"/> says <see cref="DataChange.Labels"/>.
/// </summary>
public partial class LabelBar(LabelService labelService) : CancellableComponent
{
    private bool _isEditing;
    private int? _renamingId;
    private int? _deletingId;
    private int _addedCount;
    private string? _message;

    [CascadingParameter(Name = ReadOnlyUser.CascadeName)]
    private bool IsReadOnly { get; set; }

    [Parameter, EditorRequired]
    public required List<Label> Labels { get; set; }

    /// <summary>
    /// The project the labels belong to; without one, the inbox.
    /// </summary>
    [Parameter]
    public int? ProjectId { get; set; }

    /// <summary>
    /// Whether the user may edit the labels and put one on an item: not in a project shared only to look at,
    /// where the chips still filter.
    /// </summary>
    [Parameter]
    public bool CanEdit { get; set; } = true;

    /// <summary>
    /// The label the list is filtered by, if any.
    /// </summary>
    [Parameter]
    public int? Selected { get; set; }

    [Parameter]
    public EventCallback<int?> SelectedChanged { get; set; }

    /// <summary>
    /// A chip is picked up to be dropped on an item. The list remembers the label: the browser's own drag data is not needed.
    /// </summary>
    [Parameter]
    public EventCallback<Label> OnDragStart { get; set; }

    [Parameter]
    public EventCallback OnDragEnd { get; set; }

    private Task ToggleAsync(Label label) => SelectedChanged.InvokeAsync(Selected == label.Id ? null : label.Id);

    // A span with the role of a button answers to the keys a button does.
    private Task ToggleOnKeyAsync(KeyboardEventArgs args, Label label) => args.Key is "Enter" or " " ? ToggleAsync(label) : Task.CompletedTask;

    private void ToggleEditing()
    {
        _isEditing = !_isEditing;
        CloseRow();
    }

    private void StartRenaming(Label label)
    {
        CloseRow();
        _renamingId = label.Id;
    }

    private void StartDeleting(Label label)
    {
        CloseRow();
        _deletingId = label.Id;
    }

    private void CloseRow()
    {
        _renamingId = null;
        _deletingId = null;
        _message = null;
    }

    private async Task AddAsync(string name)
    {
        await labelService.CreateAsync(ProjectId, name, Label.DefaultColour, DisposalToken);

        _message = null;
        _addedCount++;
    }

    private async Task RenameAsync(Label label, string name)
    {
        if (!await labelService.RenameAsync(label.Id, name, DisposalToken))
        {
            _message = $"There is already a label \"{name.Trim()}\" here.";
            return;
        }

        CloseRow();
    }

    // The picker has no "no colour" here, so it always hands over one.
    private async Task SetColourAsync(Label label, Colour? colour)
    {
        if (colour is { } chosen) await labelService.SetColourAsync(label.Id, chosen, DisposalToken);
    }

    private async Task DeleteAsync(Label label)
    {
        await labelService.DeleteAsync(label.Id, DisposalToken);
        CloseRow();
    }
}