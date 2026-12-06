namespace Mortar.Services;

/// <summary>
/// A label name as the sidebar lists it: once, however many projects have a label of that name.
/// </summary>
/// <param name="Name">The name the labels share.</param>
/// <param name="Colour">The colour the labels share, or null when they differ from project to project.</param>
public record LabelName(string Name, Colour? Colour);