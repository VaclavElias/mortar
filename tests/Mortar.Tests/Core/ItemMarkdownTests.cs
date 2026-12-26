namespace Mortar.Tests.Core;

public class ItemMarkdownTests
{
    [Fact]
    public void Items_BecomeTaskBoxes_TickedWhenDone_WithTheBodyIndentedUnderItsTitle()
    {
        ItemSummary[] items =
        [
            Create("Book the ferry", "Two cars.\r\n\r\n- Friday out\r\n- Sunday back  \r\n"),
            Create("Renew the passport", "", isDone: true),
            Create("Ask about the cabin", "\n\nOne line\n")
        ];

        var markdown = ItemMarkdown.ToList(items);

        markdown.Should().Be("- [ ] Book the ferry\n  Two cars.\n\n  - Friday out\n  - Sunday back\n- [x] Renew the passport\n- [ ] Ask about the cabin\n  One line");
    }

    [Fact]
    public void OneItem_IsWrittenAsTheListWritesIt()
    {
        ItemMarkdown.ToEntry("Book the ferry", "Two cars.\r\n\r\n- Friday out\r\n- Sunday back  \r\n", isDone: false).Should().Be("- [ ] Book the ferry\n  Two cars.\n\n  - Friday out\n  - Sunday back");
        ItemMarkdown.ToEntry("Renew the passport", "", isDone: true).Should().Be("- [x] Renew the passport");
    }

    [Fact]
    public void NoItems_GiveNothing()
    {
        ItemMarkdown.ToList([]).Should().BeEmpty();
    }

    private static ItemSummary Create(string title, string body, bool isDone = false) =>
        new() { Id = 1, OwnerId = 1, Title = title, Body = body, IsDone = isDone };
}