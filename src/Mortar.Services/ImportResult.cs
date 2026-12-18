namespace Mortar.Services;

/// <summary>
/// What an import did: how many items and projects it added, and what it left out, a line for each row
/// or for the whole file.
/// </summary>
public sealed record ImportResult(int Items, int Projects, IReadOnlyList<string> Problems)
{
    internal static ImportResult Nothing { get; } = new(0, 0, []);

    /// <summary>
    /// The result of a file that was not taken in at all.
    /// </summary>
    public static ImportResult Refused(string problem) => new(0, 0, [problem]);
}