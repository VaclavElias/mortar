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

    [Fact]
    public void OpenFirst_PutsTheDoneStoriesBelow_AndKeepsTheOrderOtherwise()
    {
        var story = Item(3, "Active") with { ChildItems = [Item(4, "Closed"), Item(5, "New")] };
        var sprint = new ExternalSprint("Sprint 1", [Item(1, "Closed"), Item(2, "New"), story, Item(6, "Done"), Item(7, "New")]);

        var shown = sprint.OpenFirst();

        shown.Items.Select(item => item.Id).Should().Equal(2, 3, 7, 1, 6);
        shown.Items[1].ChildItems.Select(item => item.Id).Should().Equal(4, 5);
    }

    private static ExternalItem Item(int id, string state) => new() { Id = id, Title = $"Item {id}", State = state, Address = $"https://example.com/{id}" };
}