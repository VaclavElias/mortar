namespace Mortar.Tests.Core;

/// <summary>
/// The order a page keeps its items in from one load to the next. No database is needed.
/// </summary>
public class ShownOrderTests
{
    [Fact]
    public void AFirstLoad_IsShownAsItComes()
    {
        ShownOrder.Merge([], [3, 2, 1]).Should().Equal(3, 2, 1);
    }

    [Fact]
    public void WhatIsShown_StaysWhereItIs_WhateverTheLoadSaysOfItsOrder()
    {
        // The first item was ticked, and a fresh page has it below the open ones.
        ShownOrder.Merge([1, 2, 3], [2, 3, 1]).Should().Equal(1, 2, 3);
    }

    [Fact]
    public void WhatTheLoadNoLongerHas_Goes()
    {
        ShownOrder.Merge([1, 2, 3], [3, 1]).Should().Equal(1, 3);
        ShownOrder.Merge([1, 2, 3], []).Should().BeEmpty();
    }

    [Fact]
    public void ANewcomer_ComesInWhereTheLoadHasIt_AfterTheNearestShownItemBeforeIt()
    {
        ShownOrder.Merge([5, 3, 1], [9, 5, 4, 3, 1]).Should().Equal(9, 5, 4, 3, 1);

        // Where the page's order is not the load's, the newcomer still follows the item it follows in the load.
        ShownOrder.Merge([3, 5, 1], [9, 5, 4, 3, 1]).Should().Equal(9, 3, 5, 4, 1);
    }

    [Fact]
    public void NewcomersThatComeTogether_KeepTheOrderOfTheLoad()
    {
        ShownOrder.Merge([1], [4, 3, 2, 1]).Should().Equal(4, 3, 2, 1);
        ShownOrder.Merge([1], [1, 2, 3]).Should().Equal(1, 2, 3);
        ShownOrder.Merge([1, 2], [1, 7, 8, 2, 9]).Should().Equal(1, 7, 8, 2, 9);
    }

    [Fact]
    public void AHeldItem_DoesNotComeIn_AndOneThatIsShownAlreadyStays()
    {
        var held = new HashSet<int> { 3, 2 };

        ShownOrder.Merge([1, 2], [3, 1, 2], held).Should().Equal(1, 2);
        ShownOrder.Merge([1, 2], [3, 1, 4, 2], held).Should().Equal(1, 4, 2);
    }

    [Fact]
    public void AnItemShownTwice_CountsOnce()
    {
        ShownOrder.Merge([1, 1, 2], [2, 1]).Should().Equal(1, 2);
    }
}