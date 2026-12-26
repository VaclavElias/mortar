namespace Mortar.Web.Components.Shared;

/// <summary>
/// The add boxes that are open on the cards page and what is typed in each, by project. The page keeps one and
/// hands it to every card, as it does <see cref="CardDrag"/>: a card that changes column is drawn anew, and its
/// half-typed text is still here.
/// </summary>
public sealed class CardAddBoxes
{
    private readonly Dictionary<int, string> _texts = [];

    /// <summary>
    /// Whether something is typed in any box.
    /// </summary>
    public bool HasText => _texts.Values.Any(text => !string.IsNullOrWhiteSpace(text));

    public bool IsOpen(int projectId) => _texts.ContainsKey(projectId);

    /// <summary>
    /// What is typed in a project's box; nothing while the box is closed.
    /// </summary>
    public string TextOf(int projectId) => _texts.GetValueOrDefault(projectId, "");

    /// <summary>
    /// Keeps what is typed in a project's box, which opens the box when it was closed.
    /// </summary>
    public void SetText(int projectId, string text) => _texts[projectId] = text;

    /// <summary>
    /// Closes a project's box and forgets its text.
    /// </summary>
    public void Close(int projectId) => _texts.Remove(projectId);
}