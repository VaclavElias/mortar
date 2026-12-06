namespace Mortar.Services;

/// <summary>
/// The labels a new project starts with.
/// </summary>
internal static class DefaultLabels
{
    public static List<Label> Create() =>
    [
        new() { Name = "urgent", Colour = Colour.Ivy },
        new() { Name = "waiting", Colour = Colour.Plane },
        new() { Name = "idea", Colour = Colour.Sky },
        new() { Name = "someday", Colour = Colour.Slate }
    ];
}