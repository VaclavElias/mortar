namespace Mortar.Tests.Core;

/// <summary>
/// The items a list shows, from one load to the next: what a list does with a change it is told of. The loads
/// are made up here, as a change from elsewhere would bring them. No database is needed.
/// </summary>
public class ListedItemsTests
{
    [Fact]
    public void BeforeAnythingIsLoaded_TheListSaysNothing()
    {
        var listed = new ListedItems();

        listed.IsLoaded.Should().BeFalse();
        listed.Items.Should().BeEmpty();
        listed.WaitingCount.Should().Be(0);
    }

    [Fact]
    public void TheFirstLoad_IsShownAsItComes_AndHoldsNothingBack()
    {
        var listed = new ListedItems();

        listed.Take([Item(3, "Paint"), Item(2, "Brushes"), Item(1, "Tape")], new HashSet<int> { 3 });

        listed.IsLoaded.Should().BeTrue();
        Titles(listed).Should().Equal("Paint", "Brushes", "Tape");
        listed.WaitingCount.Should().Be(0);
    }

    [Fact]
    public void AnEdit_ShowsInTheRow_WhichKeepsItsPlace()
    {
        var listed = Loaded(Item(3, "Paint"), Item(2, "Brushes"), Item(1, "Tape"));

        // The paint was ticked and renamed: a fresh list has it last, among the done ones.
        listed.Take([Item(2, "Brushes"), Item(1, "Tape"), Item(3, "White paint", isDone: true)]);

        Titles(listed).Should().Equal("White paint", "Brushes", "Tape");
        listed.Items[0].IsDone.Should().BeTrue();
    }

    [Fact]
    public void ARowWhoseItemTheListNoLongerHas_Goes()
    {
        var listed = Loaded(Item(3, "Paint"), Item(2, "Brushes"), Item(1, "Tape"));

        // The brushes were archived, or their project was taken from the user.
        listed.Take([Item(3, "Paint"), Item(1, "Tape")]);

        Titles(listed).Should().Equal("Paint", "Tape");
    }

    [Fact]
    public void ANewItem_ComesInWhereAFreshListHasIt()
    {
        var listed = Loaded(Item(3, "Paint"), Item(1, "Tape"));

        listed.Take([Item(4, "Filler"), Item(3, "Paint"), Item(2, "Brushes"), Item(1, "Tape")]);

        Titles(listed).Should().Equal("Filler", "Paint", "Brushes", "Tape");
        listed.WaitingCount.Should().Be(0);
    }

    [Fact]
    public void AnItemThatIsHeldBack_Waits_AndComesInOnceItIsNotHeld()
    {
        var listed = Loaded(Item(3, "Paint"), Item(1, "Tape"));
        var held = new HashSet<int> { 4, 3 };

        // While the user is typing or dragging: the new item waits, and the paint, which is shown, follows its change.
        listed.Take([Item(4, "Filler"), Item(3, "White paint"), Item(1, "Tape")], held);

        Titles(listed).Should().Equal("White paint", "Tape");
        listed.WaitingCount.Should().Be(1);

        // Another load while it is held leaves it waiting, with whatever else came.
        listed.Take([Item(5, "Sandpaper"), Item(4, "Filler"), Item(3, "White paint"), Item(1, "Tape")], held);

        Titles(listed).Should().Equal("Sandpaper", "White paint", "Tape");
        listed.WaitingCount.Should().Be(1);

        held.Clear();
        listed.Take([Item(5, "Sandpaper"), Item(4, "Filler"), Item(3, "White paint"), Item(1, "Tape")], held);

        Titles(listed).Should().Equal("Sandpaper", "Filler", "White paint", "Tape");
        listed.WaitingCount.Should().Be(0);
    }

    [Fact]
    public void ATick_IsTakenInAtOnce_AndTheSameAnswerTwiceChangesNothing()
    {
        var listed = Loaded(Item(3, "Paint"), Item(1, "Tape"));
        var answer = new ItemDoneResult(ChangeOutcome.Saved, 1, true);

        listed.Apply(answer).Should().BeTrue();
        listed.Apply(answer).Should().BeFalse();

        Titles(listed).Should().Equal("Paint", "Tape");
        listed.Items[1].IsDone.Should().BeTrue();
    }

    [Fact]
    public void AnAnswerThatSaysNothingOfWhatIsStored_OrIsForAnItemTheListDoesNotShow_ChangesNothing()
    {
        var listed = Loaded(Item(3, "Paint"));

        listed.Apply(new ItemDoneResult(ChangeOutcome.ReadOnly, 3)).Should().BeFalse();
        listed.Apply(new ItemDoneResult(ChangeOutcome.Unavailable, 3)).Should().BeFalse();
        listed.Apply(new ItemDoneResult(ChangeOutcome.Saved, 99, true)).Should().BeFalse();

        listed.Items.Should().ContainSingle().Which.IsDone.Should().BeFalse();
    }

    private static ListedItems Loaded(params ItemSummary[] items)
    {
        var listed = new ListedItems();
        listed.Take(items);

        return listed;
    }

    private static ItemSummary Item(int id, string title, bool isDone = false) => new() { Id = id, OwnerId = 1, Title = title, IsDone = isDone };

    private static IEnumerable<string> Titles(ListedItems listed) => listed.Items.Select(item => item.Title);
}