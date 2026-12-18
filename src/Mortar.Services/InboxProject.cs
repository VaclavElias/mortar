namespace Mortar.Services;

/// <summary>
/// The inbox a new user starts with: a project like any other, with the default labels.
/// </summary>
internal static class InboxProject
{
    internal static Project Create(DateTime now)
    {
        var inbox = new Project { Name = "Inbox", IsInbox = true, CreatedAt = now };
        inbox.Labels.AddRange(DefaultLabels.Create());

        return inbox;
    }
}