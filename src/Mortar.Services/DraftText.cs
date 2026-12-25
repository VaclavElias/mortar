namespace Mortar.Services;

/// <summary>
/// One text of an <see cref="ItemDraft"/>, the title or the notes: the stored text the user's edit began from,
/// the text in the box, and, when somebody else changed it meanwhile, what is stored now.
/// </summary>
/// <param name="stored">The text as it was loaded.</param>
/// <param name="isRequired">A title: it is stored trimmed, and an emptied one counts as untouched.</param>
public sealed class DraftText(string stored, bool isRequired = false)
{
    /// <summary>
    /// The stored text the edit began from. A save goes through only while this is still what is stored.
    /// </summary>
    public string Original { get; private set; } = stored;

    /// <summary>
    /// What is in the box, as the user typed it.
    /// </summary>
    public string Current { get; set; } = stored;

    /// <summary>
    /// What is stored now, while it is neither the text the edit began from nor the user's own: somebody else
    /// changed it, and the user chooses with <see cref="KeepMine"/> or <see cref="TakeStored"/>. Null without a conflict.
    /// </summary>
    public string? Conflicting { get; private set; }

    public bool IsEdited => ToEdit().IsEdited;

    /// <summary>
    /// Takes in what is stored now, as a reload of the item found it. A text the user has not touched follows it.
    /// One the user has edited keeps both of its texts, and a stored text that is neither of them is the conflict.
    /// </summary>
    public void See(string stored)
    {
        ArgumentNullException.ThrowIfNull(stored);

        var edit = ToEdit();

        if (!edit.IsEdited)
        {
            Original = Current = stored;
            Conflicting = null;

            return;
        }

        // Somebody stored just what the user typed, and nothing is left to save.
        if (TextEdit.Same(stored, edit.Current))
        {
            Original = stored;
        }

        Conflicting = edit.ConflictsWith(stored) ? stored : null;
    }

    /// <summary>
    /// The user's text is to replace the conflicting one. The edit now begins from the text the user was shown,
    /// so the next save goes through only if that is still what is stored.
    /// </summary>
    public void KeepMine()
    {
        if (Conflicting is null) return;

        Original = Conflicting;
        Conflicting = null;
    }

    /// <summary>
    /// The user gives their text up for the stored one.
    /// </summary>
    public void TakeStored()
    {
        if (Conflicting is null) return;

        Original = Current = Conflicting;
        Conflicting = null;
    }

    /// <summary>
    /// Takes in what is stored after a save that sent <paramref name="sent"/>. What the save stored, or found
    /// stored already, is where the next edit begins, and what the user typed meanwhile stays an edit.
    /// Any other text is seen as a reload is.
    /// </summary>
    internal void SeeAfterSave(string stored, string sent)
    {
        if (!TextEdit.Same(stored, sent))
        {
            See(stored);

            return;
        }

        Original = stored;
        Conflicting = null;
    }

    internal TextEdit ToEdit()
    {
        if (!isRequired) return new TextEdit(Original, Current);

        return new TextEdit(Original, string.IsNullOrWhiteSpace(Current) ? Original : Current.Trim());
    }
}