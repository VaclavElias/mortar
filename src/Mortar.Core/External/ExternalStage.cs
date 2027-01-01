namespace Mortar.Core;

/// <summary>
/// How far a work item of an external source is, in the three steps Mortar tells apart. The source's own word for
/// it is <see cref="ExternalItem.State"/>.
/// </summary>
public enum ExternalStage
{
    New,
    Active,
    Done
}