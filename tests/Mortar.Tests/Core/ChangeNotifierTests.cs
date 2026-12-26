namespace Mortar.Tests.Core;

/// <summary>
/// What <see cref="ChangeNotifier"/> says of a change. No database is needed.
/// </summary>
public class ChangeNotifierTests
{
    [Fact]
    public void AChange_IsSaidWithItsKind_AndTheItemsItTouched()
    {
        var changes = new ChangeNotifier();
        var heard = new List<ChangeNotice>();
        changes.Changed += heard.Add;

        changes.Notify(DataChange.Projects);
        changes.Notify(new ChangeNotice(DataChange.Items) { ItemIds = [7, 8] });

        heard.Should().HaveCount(2);
        heard[0].Should().Match<ChangeNotice>(notice => notice.Kind == DataChange.Projects && notice.ItemIds.Count == 0 && !notice.IsFromElsewhere);
        heard[1].Kind.Should().Be(DataChange.Items);
        heard[1].ItemIds.Should().Equal(7, 8);
        heard[1].IsFromElsewhere.Should().BeFalse();
    }

    [Fact]
    public void AChangeFromElsewhere_SaysSo()
    {
        var changes = new ChangeNotifier();
        var heard = new List<ChangeNotice>();
        changes.Changed += heard.Add;

        changes.Notify(new ChangeNotice(DataChange.ItemCaptured) { ItemIds = [9], IsFromElsewhere = true });

        heard.Should().ContainSingle().Which.Should().Match<ChangeNotice>(notice => notice.Kind == DataChange.ItemCaptured && notice.IsFromElsewhere);
    }

    [Fact]
    public void ANotice_MayConcernTheItemsItNames_AndEveryItemWhenItNamesNone()
    {
        var naming = new ChangeNotice(DataChange.Items) { ItemIds = [7, 8] };

        naming.MayConcern(7).Should().BeTrue();
        naming.MayConcern(9).Should().BeFalse();
        new ChangeNotice(DataChange.ItemCaptured).MayConcern(9).Should().BeTrue();
    }

    [Fact]
    public void WithNobodyListening_AChangeIsSaidToNobody()
    {
        var changes = new ChangeNotifier();

        var saying = () => changes.Notify(DataChange.Labels);

        saying.Should().NotThrow();
    }
}