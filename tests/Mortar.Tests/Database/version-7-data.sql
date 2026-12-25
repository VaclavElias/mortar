-- What a database at version 7 held, written as the application of that version wrote it. The tests of an
-- upgrade (UpgradeTests) build a database from 001 to 007, run this, and then run the later scripts.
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

-- Ben never chose anything: his settings are the empty object that script 002 gave every user.
INSERT INTO dbo.Users (DisplayName, Email, AvatarUrl, CreatedAt, Settings)
VALUES (N'Ann', N'ann@example.com', N'https://example.com/ann.png', @day, N'{}');
DECLARE @ann int = SCOPE_IDENTITY();

INSERT INTO dbo.Users (DisplayName, Email, AvatarUrl, CreatedAt, Settings)
VALUES (N'Ben', N'ben@example.com', NULL, DATEADD(DAY, 1, @day), N'{}');
DECLARE @ben int = SCOPE_IDENTITY();

INSERT INTO dbo.UserLogins (Provider, ProviderKey, UserId)
VALUES (N'google', N'upgrade-ann', @ann), (N'microsoft', N'upgrade-ben', @ben);

-- Projects: the inbox has position 0, the others the place their owner gave them.
INSERT INTO dbo.Projects (OwnerId, Name, IsInbox, CreatedAt, Colour, Position) VALUES (@ann, N'Inbox', 1, @day, NULL, 0);
DECLARE @annInbox int = SCOPE_IDENTITY();

INSERT INTO dbo.Projects (OwnerId, Name, IsInbox, CreatedAt, Colour, Position) VALUES (@ann, N'Shopping', 0, @day, N'Sky', 2);
DECLARE @shopping int = SCOPE_IDENTITY();

INSERT INTO dbo.Projects (OwnerId, Name, IsInbox, CreatedAt, Colour, Position) VALUES (@ann, N'Home DIY', 0, @day, N'Ivy', 1);
DECLARE @homeDiy int = SCOPE_IDENTITY();

INSERT INTO dbo.Projects (OwnerId, Name, IsInbox, CreatedAt, Colour, Position) VALUES (@ann, N'Private notes', 0, @day, NULL, 3);
DECLARE @privateNotes int = SCOPE_IDENTITY();

INSERT INTO dbo.Projects (OwnerId, Name, IsInbox, CreatedAt, Colour, Position) VALUES (@ben, N'Inbox', 1, DATEADD(DAY, 1, @day), NULL, 0);
DECLARE @benInbox int = SCOPE_IDENTITY();

INSERT INTO dbo.Projects (OwnerId, Name, IsInbox, CreatedAt, Colour, Position) VALUES (@ben, N'Garden', 0, DATEADD(DAY, 1, @day), N'Park', 2);
DECLARE @garden int = SCOPE_IDENTITY();

-- A member's place for a shared project is the member's own.
INSERT INTO dbo.ProjectMembers (ProjectId, UserId, Role, Position, AddedAt)
VALUES (@shopping, @ben, N'Editor', 1, DATEADD(DAY, 2, @day)), (@homeDiy, @ben, N'Viewer', 3, DATEADD(DAY, 2, @day));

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
INSERT INTO dbo.Items (OwnerId, CreatedById, Title, Body, IsDone, IsArchived, CreatedAt, UpdatedAt)
VALUES (@ann, @ben, N'Buy white paint', N'Two tins.', 0, 0, DATEADD(HOUR, 1, @day), DATEADD(HOUR, 30, @day));
DECLARE @paint int = SCOPE_IDENTITY();

INSERT INTO dbo.Items (OwnerId, CreatedById, Title, Body, IsDone, IsArchived, CreatedAt, UpdatedAt)
VALUES (@ann, @ann, N'Fix the gutter', N'Call **two** roofers.', 1, 0, DATEADD(HOUR, 2, @day), DATEADD(HOUR, 31, @day));
DECLARE @gutter int = SCOPE_IDENTITY();

INSERT INTO dbo.Items (OwnerId, CreatedById, Title, Body, IsDone, IsArchived, CreatedAt, UpdatedAt)
VALUES (@ann, @ann, N'Sort the post', N'', 0, 0, DATEADD(HOUR, 3, @day), DATEADD(HOUR, 3, @day));
DECLARE @post int = SCOPE_IDENTITY();

INSERT INTO dbo.Items (OwnerId, CreatedById, Title, Body, IsDone, IsArchived, CreatedAt, UpdatedAt)
VALUES (@ann, @ann, N'Old receipts', N'', 1, 1, DATEADD(HOUR, 4, @day), DATEADD(HOUR, 32, @day));
DECLARE @receipts int = SCOPE_IDENTITY();

INSERT INTO dbo.Items (OwnerId, CreatedById, Title, Body, IsDone, IsArchived, CreatedAt, UpdatedAt)
VALUES (@ann, @ann, N'Diary', N'Not for anybody else.', 0, 0, DATEADD(HOUR, 5, @day), DATEADD(HOUR, 5, @day));
DECLARE @diary int = SCOPE_IDENTITY();

INSERT INTO dbo.Items (OwnerId, CreatedById, Title, Body, IsDone, IsArchived, CreatedAt, UpdatedAt)
VALUES (@ben, @ben, N'Plant the tulips', N'', 0, 0, DATEADD(HOUR, 6, @day), DATEADD(HOUR, 6, @day));
DECLARE @tulips int = SCOPE_IDENTITY();

INSERT INTO dbo.Items (OwnerId, CreatedById, Title, Body, IsDone, IsArchived, CreatedAt, UpdatedAt)
VALUES (@ben, @ben, N'Call the plumber', N'', 0, 1, DATEADD(HOUR, 7, @day), DATEADD(HOUR, 33, @day));
DECLARE @plumber int = SCOPE_IDENTITY();

-- The gutter is in a shared project and in a private one; an item in no other project is in its owner's inbox.
INSERT INTO dbo.ItemProjects (ItemId, ProjectId)
VALUES (@paint, @shopping), (@paint, @homeDiy), (@gutter, @homeDiy), (@gutter, @privateNotes), (@post, @annInbox),
       (@receipts, @shopping), (@diary, @privateNotes), (@tulips, @garden), (@plumber, @benInbox);

INSERT INTO dbo.ItemLabels (ItemId, LabelId)
VALUES (@paint, @shoppingUrgent), (@paint, @homeUrgent), (@gutter, @homeUrgent), (@post, @annIdea), (@receipts, @soon), (@tulips, @spring);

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

-- Ann chose a colour, a layout and a density, and the cards page remembers the view she had open. Her settings
-- name only those: what a setting added later is for her is that setting's default.
UPDATE dbo.Users
SET Settings = CONCAT(N'{"PrimaryColour":"Leaf","CardLabels":"Dots","CardLayout":"Wide","CardsViewId":', @homeView, N',"Density":"Cosy"}')
WHERE Id = @ann;

-- The key that signs the cookies stays as it is.
INSERT INTO dbo.DataProtectionKeys (FriendlyName, Xml) VALUES (N'key-upgrade', N'<key id="upgrade" />');