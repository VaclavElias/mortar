-- Mortar schema, version 7: a star is a user's own.
-- Run once against a database at version 6, for example:
--   sqlcmd -S "(localdb)\MSSQLLocalDB" -d Mortar -I -b -i sql\007-item-stars.sql
-- The script is one batch in one transaction: it applies completely or not at all.
-- It drops Items.IsStarred, so the application of version 6 does not run against the database afterwards.

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

IF OBJECT_ID(N'dbo.SchemaVersions') IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 6)
    THROW 50000, N'Schema version 6 is missing: run 006-invitations.sql first.', 1;

IF EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 7)
    THROW 50000, N'Schema version 7 is already applied.', 1;

BEGIN TRANSACTION;

-- Who starred which item. Everybody who sees an item stars it for themselves, and nobody sees another's star.
CREATE TABLE dbo.ItemStars
(
    ItemId int NOT NULL CONSTRAINT FK_ItemStars_Items REFERENCES dbo.Items (Id) ON DELETE CASCADE,
    UserId int NOT NULL CONSTRAINT FK_ItemStars_Users REFERENCES dbo.Users (Id) ON DELETE CASCADE,
    CONSTRAINT PK_ItemStars PRIMARY KEY (ItemId, UserId)
);

CREATE INDEX IX_ItemStars_UserId ON dbo.ItemStars (UserId);

-- A star that exists becomes the star of the item's owner, whoever set it.
-- The statements run as their own batch, inside this transaction: compiled with the batch around them, they would
-- stop a second run on the missing column before it could say that the version is applied.
EXEC sys.sp_executesql N'
    INSERT INTO dbo.ItemStars (ItemId, UserId)
    SELECT Id, OwnerId FROM dbo.Items WHERE IsStarred = 1;

    ALTER TABLE dbo.Items DROP CONSTRAINT DF_Items_IsStarred;
    ALTER TABLE dbo.Items DROP COLUMN IsStarred;';

INSERT INTO dbo.SchemaVersions (Version) VALUES (7);

COMMIT TRANSACTION;