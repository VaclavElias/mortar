using Mortar.Domain;

namespace Mortar.Services;

/// <summary>
/// The labels a new project starts with. A colour is the name of a Bootstrap theme.
/// </summary>
internal static class DefaultLabels
{
    public static List<Label> Create() =>
    [
        new() { Name = "urgent", Colour = "danger" },
        new() { Name = "waiting", Colour = "warning" },
        new() { Name = "idea", Colour = "info" },
        new() { Name = "someday", Colour = "secondary" }
    ];
}