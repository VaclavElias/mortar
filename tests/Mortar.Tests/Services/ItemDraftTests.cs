namespace Mortar.Tests.Services;

/// <summary>
/// What an item's dialog keeps of the title and the notes while the user edits them, without a database.
/// </summary>
public class ItemDraftTests
{
    [Fact]
    public void ANewDraft_HasNothingToSave()
    {
        var draft = new ItemDraft(7, "Buy white paint", "Two tins.");

        draft.HasEdits.Should().BeFalse();
        draft.ToEdit().Should().Be(new ItemTextEdit(7, new TextEdit("Buy white paint", "Buy white paint"), new TextEdit("Two tins.", "Two tins.")));
    }

    [Fact]
    public void ATextTheUserHasNotTouched_FollowsWhatIsStored()
    {
        var draft = new ItemDraft(7, "Buy paint", "");

        draft.See("Buy white paint", "Two tins.");

        draft.Title.Current.Should().Be("Buy white paint");
        draft.Body.Current.Should().Be("Two tins.");
        draft.HasEdits.Should().BeFalse();
        draft.Body.Conflicting.Should().BeNull();
    }

    [Fact]
    public void ATextTheUserIsEditing_KeepsBothOfItsTexts_ThroughAReload()
    {
        var draft = new ItemDraft(7, "Buy paint", "");
        draft.Body.Current = "Mine";

        draft.See("Buy white paint", "");

        draft.Title.Current.Should().Be("Buy white paint", "the title was not touched");
        draft.Body.Should().BeEquivalentTo(new { Original = "", Current = "Mine", Conflicting = (string?)null, IsEdited = true });
    }

    [Fact]
    public void AStoredTextThatIsNeitherTheUsersNorTheOneTheEditBeganFrom_IsAConflict()
    {
        var draft = new ItemDraft(7, "Buy paint", "");
        draft.Body.Current = "Mine";

        draft.See("Buy paint", "Theirs");

        draft.Body.Conflicting.Should().Be("Theirs");
        draft.Body.Current.Should().Be("Mine");
        draft.ToEdit().Body.Should().Be(new TextEdit("", "Mine"), "the edit still begins from what the user saw, so a save cannot overwrite the new text");
    }

    [Fact]
    public void KeepingMine_BeginsTheEditFromTheTextThatWasShown()
    {
        var draft = new ItemDraft(7, "Buy paint", "");
        draft.Body.Current = "Mine";
        draft.See("Buy paint", "Theirs");

        draft.Body.KeepMine();

        draft.Body.Conflicting.Should().BeNull();
        draft.ToEdit().Body.Should().Be(new TextEdit("Theirs", "Mine"));

        // A third text came meanwhile: it is the conflict now, and the user's is still not what is stored.
        draft.See("Buy paint", "Theirs, once more");

        draft.Body.Conflicting.Should().Be("Theirs, once more");
        draft.ToEdit().Body.Should().Be(new TextEdit("Theirs", "Mine"));
    }

    [Fact]
    public void TakingTheStoredText_GivesTheUsersUp()
    {
        var draft = new ItemDraft(7, "Buy paint", "");
        draft.Body.Current = "Mine";
        draft.See("Buy paint", "Theirs");

        draft.Body.TakeStored();

        draft.Body.Should().BeEquivalentTo(new { Original = "Theirs", Current = "Theirs", Conflicting = (string?)null, IsEdited = false });
    }

    [Fact]
    public void WhenSomebodyStoredJustWhatTheUserTyped_NothingIsLeftToSave()
    {
        var draft = new ItemDraft(7, "Buy paint", "");
        draft.Body.Current = "Two tins.";

        draft.See("Buy paint", "Two tins.");

        draft.HasEdits.Should().BeFalse();
        draft.Body.Conflicting.Should().BeNull();
    }

    [Fact]
    public void AfterASave_WhatWasTypedMeanwhile_IsStillAnEdit_AndNoConflict()
    {
        var draft = new ItemDraft(7, "Buy paint", "");
        draft.Body.Current = "Two";
        var edit = draft.ToEdit();
        draft.Body.Current = "Two tins.";

        draft.Apply(edit, new ItemTextResult(ChangeOutcome.Saved, "Buy paint", "Two"));

        draft.Body.Should().BeEquivalentTo(new { Original = "Two", Current = "Two tins.", Conflicting = (string?)null, IsEdited = true });
    }

    [Fact]
    public void AfterASaveThatMetAConflict_TheStoredTextIsShown_AndTheOtherTextIsSaved()
    {
        var draft = new ItemDraft(7, "Buy paint", "");
        draft.Title.Current = "Buy white paint";
        draft.Body.Current = "Mine";
        var edit = draft.ToEdit();

        draft.Apply(edit, new ItemTextResult(ChangeOutcome.Conflict, "Buy white paint", "Theirs"));

        draft.Title.IsEdited.Should().BeFalse();
        draft.Body.Conflicting.Should().Be("Theirs");
        draft.Body.Current.Should().Be("Mine");
    }

    [Fact]
    public void ASaveThatReadNothing_LeavesTheDraftAsItIs()
    {
        var draft = new ItemDraft(7, "Buy paint", "");
        draft.Body.Current = "Mine";
        var edit = draft.ToEdit();

        draft.Apply(edit, new ItemTextResult(ChangeOutcome.Unavailable));

        draft.Body.Should().BeEquivalentTo(new { Original = "", Current = "Mine", Conflicting = (string?)null, IsEdited = true });
    }

    [Fact]
    public void ATitle_IsTrimmed_AndAnEmptiedOneGoesBackToWhatItWas()
    {
        var draft = new ItemDraft(7, "Buy paint", "");

        draft.Title.Current = "Buy paint  ";

        draft.HasEdits.Should().BeFalse("a space at the end of a title is not stored");

        draft.Title.Current = "  Buy white paint ";

        draft.ToEdit().Title.Should().Be(new TextEdit("Buy paint", "Buy white paint"));

        draft.Title.Current = "   ";

        draft.ToEdit().Title.IsEdited.Should().BeFalse();
        draft.Title.Current.Should().Be("Buy paint");
    }

    [Fact]
    public void InTheNotes_ACapitalAndASpaceAtTheEnd_AreEdits()
    {
        var draft = new ItemDraft(7, "Buy paint", "two tins");

        draft.Body.Current = "Two tins";

        draft.Body.IsEdited.Should().BeTrue();

        draft.Body.Current = "two tins ";

        draft.Body.IsEdited.Should().BeTrue();
    }
}