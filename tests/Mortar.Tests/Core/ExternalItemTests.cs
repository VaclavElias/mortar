namespace Mortar.Tests.Core;

/// <summary>
/// What Mortar makes of a work item's state, and the count a story shows of its tasks.
/// </summary>
public class ExternalItemTests
{
    [Theory]
    [InlineData("New", ExternalStage.New)]
    [InlineData("To Do", ExternalStage.New)]
    [InlineData("", ExternalStage.New)]
    [InlineData("Active", ExternalStage.Active)]
    [InlineData("Resolved", ExternalStage.Active)]
    [InlineData("In Progress", ExternalStage.Active)]
    [InlineData("Some state of a process of one's own", ExternalStage.Active)]
    [InlineData("Closed", ExternalStage.Done)]
    [InlineData(" done ", ExternalStage.Done)]
    [InlineData("Removed", ExternalStage.Done)]
    public void StageOf_TellsThreeStepsApart(string state, ExternalStage expected) => ExternalItem.StageOf(state).Should().Be(expected);

    [Fact]
    public void AStory_CountsItsClosedTasks()
    {
        var story = Item(1, "Active") with { ChildItems = [Item(2, "Closed"), Item(3, "New"), Item(4, "Done")] };

        story.DoneChildItems.Should().Be(2);
        story.IsDone.Should().BeFalse();
        new ExternalSprint("Sprint 1", [story]).HasChildItems.Should().BeTrue();
        new ExternalSprint("Sprint 2", [Item(5, "New")]).HasChildItems.Should().BeFalse();
    }

    private static ExternalItem Item(int id, string state) => new() { Id = id, Title = $"Item {id}", State = state, Address = $"https://example.com/{id}" };
}