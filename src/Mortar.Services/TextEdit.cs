namespace Mortar.Services;

/// <summary>
/// One text as a user edited it: the stored text the edit began from, and what it came to.
/// A text that was not edited has the same twice.
/// </summary>
public readonly record struct TextEdit(string Original, string Current)
{
    /// <summary>
    /// Whether the user changed the text. Letters are compared one by one: a capital is a change, and so is a space at the end.
    /// </summary>
    public bool IsEdited => !Same(Original, Current);

    /// <summary>
    /// Whether the edit may be written over the stored text: it is still the text the edit began from.
    /// </summary>
    internal bool CanReplace(string stored) => IsEdited && Same(stored, Original);

    /// <summary>
    /// Whether the stored text is a third one, neither what the edit began from nor what it came to:
    /// somebody else changed it meanwhile.
    /// </summary>
    internal bool ConflictsWith(string stored) => IsEdited && !Same(stored, Original) && !Same(stored, Current);

    internal static bool Same(string one, string other) => string.Equals(one, other, StringComparison.Ordinal);
}