-- What a database at version 1 held, written as the application of that version wrote it. The tests of an
-- upgrade (UpgradeTests) build a database from 001-initial.sql, run this, and then run the later scripts.
-- Never change it to suit a later script: it stands for rows that are there already, and the script is what has
-- to cope with them. Whatever else a script must meet goes in that script's own test, as SQL of its own.
-- It is one batch, so that a test sends it as one command.
--
-- Ann owns Shopping, Home DIY and Private notes. Ben owns Garden, is an editor of Shopping and a viewer of Home DIY.
-- Each has the cards in an order of their own: Ann has Home DIY before Shopping, Ben has Shopping first and Home DIY last.
-- The paint is in both shared projects, with the label "urgent" of each, and both of them starred it.

SET XACT_ABORT ON;
SET NOCOUNT ON;

DECLARE @day datetime2(3) = '2026-12-01T09:00:00';

-- Ben never chose anything: his settings are the empty object that every user starts with.
INSERT INTO dbo.Users (DisplayName, Email, AvatarUrl, CreatedAt, Settings)
VALUES (N'Ann', N'ann@example.com', N'https://example.com/ann.png', @day, N'{}');
DECLARE @ann int = SCOPE_IDENTITY();

INSERT INTO dbo.Users (DisplayName, Email, AvatarUrl, CreatedAt, Settings)
VALUES (N'Ben', N'ben@example.com', NULL, DATEADD(DAY, 1, @day), N'{}');
DECLARE @ben int = SCOPE_IDENTITY();

INSERT INTO dbo.UserLogins (Provider, ProviderKey, UserId)
VALUES (N'google', N'upgrade-ann', @ann), (N'microsoft', N'upgrade-ben', @ben);

INSERT INTO dbo.Projects (OwnerId, Name, IsInbox, CreatedAt, Colour) VALUES (@ann, N'Inbox', 1, @day, NULL);
DECLARE @annInbox int = SCOPE_IDENTITY();

INSERT INTO dbo.Projects (OwnerId, Name, IsInbox, CreatedAt, Colour) VALUES (@ann, N'Shopping', 0, @day, N'Sky');
DECLARE @shopping int = SCOPE_IDENTITY();

INSERT INTO dbo.Projects (OwnerId, Name, IsInbox, CreatedAt, Colour) VALUES (@ann, N'Home DIY', 0, @day, N'Ivy');
DECLARE @homeDiy int = SCOPE_IDENTITY();

INSERT INTO dbo.Projects (OwnerId, Name, IsInbox, CreatedAt, Colour) VALUES (@ann, N'Private notes', 0, @day, NULL);
DECLARE @privateNotes int = SCOPE_IDENTITY();

INSERT INTO dbo.Projects (OwnerId, Name, IsInbox, CreatedAt, Colour) VALUES (@ben, N'Inbox', 1, DATEADD(DAY, 1, @day), NULL);
DECLARE @benInbox int = SCOPE_IDENTITY();

INSERT INTO dbo.Projects (OwnerId, Name, IsInbox, CreatedAt, Colour) VALUES (@ben, N'Garden', 0, DATEADD(DAY, 1, @day), N'Park');
DECLARE @garden int = SCOPE_IDENTITY();

INSERT INTO dbo.ProjectMembers (ProjectId, UserId, Role, AddedAt)
VALUES (@shopping, @ben, N'Editor', DATEADD(DAY, 2, @day)), (@homeDiy, @ben, N'Viewer', DATEADD(DAY, 2, @day));

-- A link that was handed out and not used yet.
INSERT INTO dbo.ProjectInvitations (ProjectId, TokenHash, Role, CreatedAt, ExpiresAt)
VALUES (@shopping, HASHBYTES('SHA2_256', N'a link that was handed out'), N'Viewer', DATEADD(DAY, 2, @day), DATEADD(DAY, 9, @day));

-- Labels: "urgent" is two labels, one of each shared project, in two colours.
INSERT INTO dbo.Labels (ProjectId, Name, Colour) VALUES (@shopping, N'urgent', N'Sky');
DECLARE @shoppingUrgent int = SCOPE_IDENTITY();

INSERT INTO dbo.Labels (ProjectId, Name, Colour) VALUES (@homeDiy, N'urgent', N'Ivy');
DECLARE @homeUrgent int = SCOPE_IDENTITY();

INSERT INTO dbo.Labels (ProjectId, Name, Colour) VALUES (@shopping, N'soon', N'Park');
DECLARE @soon int = SCOPE_IDENTITY();

INSERT INTO dbo.Labels (ProjectId, Name, Colour) VALUES (@annInbox, N'idea', N'Leaf');
DECLARE @annIdea int = SCOPE_IDENTITY();

INSERT INTO dbo.Labels (ProjectId, Name, Colour) VALUES (@benInbox, N'idea', N'Slate');

INSERT INTO dbo.Labels (ProjectId, Name, Colour) VALUES (@garden, N'spring', N'Canopy');
DECLARE @spring int = SCOPE_IDENTITY();

-- Items. What Ben added to Ann's project is Ann's, with Ben as the one who added it.
-- An item that is done or archived says when, and that was its last change.
INSERT INTO dbo.Items (OwnerId, CreatedById, Title, Body, DoneAt, ArchivedAt, CreatedAt, UpdatedAt)
VALUES (@ann, @ben, N'Buy white paint', N'Two tins.', NULL, NULL, DATEADD(HOUR, 1, @day), DATEADD(HOUR, 30, @day));
DECLARE @paint int = SCOPE_IDENTITY();

INSERT INTO dbo.Items (OwnerId, CreatedById, Title, Body, DoneAt, ArchivedAt, CreatedAt, UpdatedAt)
VALUES (@ann, @ann, N'Fix the gutter', N'Call **two** roofers.', DATEADD(HOUR, 31, @day), NULL, DATEADD(HOUR, 2, @day), DATEADD(HOUR, 31, @day));
DECLARE @gutter int = SCOPE_IDENTITY();

INSERT INTO dbo.Items (OwnerId, CreatedById, Title, Body, DoneAt, ArchivedAt, CreatedAt, UpdatedAt)
VALUES (@ann, @ann, N'Sort the post', N'', NULL, NULL, DATEADD(HOUR, 3, @day), DATEADD(HOUR, 3, @day));
DECLARE @post int = SCOPE_IDENTITY();

INSERT INTO dbo.Items (OwnerId, CreatedById, Title, Body, DoneAt, ArchivedAt, CreatedAt, UpdatedAt)
VALUES (@ann, @ann, N'Old receipts', N'', DATEADD(HOUR, 32, @day), DATEADD(HOUR, 32, @day), DATEADD(HOUR, 4, @day), DATEADD(HOUR, 32, @day));
DECLARE @receipts int = SCOPE_IDENTITY();

INSERT INTO dbo.Items (OwnerId, CreatedById, Title, Body, DoneAt, ArchivedAt, CreatedAt, UpdatedAt)
VALUES (@ann, @ann, N'Diary', N'Not for anybody else.', NULL, NULL, DATEADD(HOUR, 5, @day), DATEADD(HOUR, 5, @day));
DECLARE @diary int = SCOPE_IDENTITY();

INSERT INTO dbo.Items (OwnerId, CreatedById, Title, Body, DoneAt, ArchivedAt, CreatedAt, UpdatedAt)
VALUES (@ben, @ben, N'Plant the tulips', N'', NULL, NULL, DATEADD(HOUR, 6, @day), DATEADD(HOUR, 6, @day));
DECLARE @tulips int = SCOPE_IDENTITY();

INSERT INTO dbo.Items (OwnerId, CreatedById, Title, Body, DoneAt, ArchivedAt, CreatedAt, UpdatedAt)
VALUES (@ben, @ben, N'Call the plumber', N'', NULL, DATEADD(HOUR, 33, @day), DATEADD(HOUR, 7, @day), DATEADD(HOUR, 33, @day));
DECLARE @plumber int = SCOPE_IDENTITY();

-- The gutter is in a shared project and in a private one; an item in no other project is in its owner's inbox.
-- A place names the owner of its item, who is the owner of its project too.
INSERT INTO dbo.ItemProjects (ItemId, ProjectId, OwnerId)
VALUES (@paint, @shopping, @ann), (@paint, @homeDiy, @ann), (@gutter, @homeDiy, @ann), (@gutter, @privateNotes, @ann), (@post, @annInbox, @ann),
       (@receipts, @shopping, @ann), (@diary, @privateNotes, @ann), (@tulips, @garden, @ben), (@plumber, @benInbox, @ben);

-- A label is on its item in the label's own project: the paint has the "urgent" of each of its two.
INSERT INTO dbo.ItemProjectLabels (ItemId, ProjectId, LabelId)
VALUES (@paint, @shopping, @shoppingUrgent), (@paint, @homeDiy, @homeUrgent), (@gutter, @homeDiy, @homeUrgent), (@post, @annInbox, @annIdea),
       (@receipts, @shopping, @soon), (@tulips, @garden, @spring);

-- A star is each user's own.
INSERT INTO dbo.ItemStars (ItemId, UserId)
VALUES (@paint, @ann), (@paint, @ben), (@diary, @ann), (@tulips, @ben);

-- Views. Ben's holds a project of his own and one that is shared with him.
INSERT INTO dbo.Views (OwnerId, Name) VALUES (@ann, N'Home');
DECLARE @homeView int = SCOPE_IDENTITY();

INSERT INTO dbo.Views (OwnerId, Name) VALUES (@ann, N'Quiet');
DECLARE @quietView int = SCOPE_IDENTITY();

INSERT INTO dbo.Views (OwnerId, Name) VALUES (@ben, N'Shared');
DECLARE @sharedView int = SCOPE_IDENTITY();

INSERT INTO dbo.ViewProjects (ViewId, ProjectId)
VALUES (@homeView, @homeDiy), (@homeView, @shopping), (@quietView, @privateNotes), (@sharedView, @shopping), (@sharedView, @garden);

-- Each user's default order, one list with the inbox first: the member's place for a shared project is the member's own.
INSERT INTO dbo.CardArrangements (UserId, ViewId, ColumnCount, Columns, ChangedAt)
VALUES (@ann, NULL, NULL, CONCAT(N'[[', @annInbox, N',', @homeDiy, N',', @shopping, N',', @privateNotes, N']]'), DATEADD(DAY, 3, @day)),
       (@ben, NULL, NULL, CONCAT(N'[[', @benInbox, N',', @shopping, N',', @garden, N',', @homeDiy, N']]'), DATEADD(DAY, 3, @day));

-- Ann arranged her view "Home" for two columns: the inbox to the left, and to the right Shopping above Home DIY,
-- which is not her default order.
INSERT INTO dbo.CardArrangements (UserId, ViewId, ColumnCount, Columns, ChangedAt)
VALUES (@ann, @homeView, 2, CONCAT(N'[[', @annInbox, N'],[', @shopping, N',', @homeDiy, N']]'), DATEADD(DAY, 4, @day));

-- Ann chose a colour, a layout and a density, and the cards page remembers the view she had open. Her settings
-- name only those: what a setting added later is for her is that setting's default.
UPDATE dbo.Users
SET Settings = CONCAT(N'{"PrimaryColour":"Leaf","CardLabels":"Dots","CardLayout":"Wide","CardsViewId":', @homeView, N',"Density":"Cosy"}')
WHERE Id = @ann;

-- The key that signs the cookies stays as it is.
INSERT INTO dbo.DataProtectionKeys (FriendlyName, Xml) VALUES (N'key-upgrade', N'<key id="upgrade" />');