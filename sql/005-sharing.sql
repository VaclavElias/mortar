-- Mortar schema, version 5: a project's members, and who added an item.
-- Run once against a database at version 4, for example:
--   sqlcmd -S "(localdb)\MSSQLLocalDB" -d Mortar -I -b -i sql\005-sharing.sql
-- The script is one batch in one transaction: it applies completely or not at all.

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

IF OBJECT_ID(N'dbo.SchemaVersions') IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 4)
    THROW 50000, N'Schema version 4 is missing: run 004-project-positions.sql first.', 1;

IF EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 5)
    THROW 50000, N'Schema version 5 is already applied.', 1;

BEGIN TRANSACTION;

-- The users a project is shared with. Its owner stays Projects.OwnerId and has no row here.
-- Position is the member's own place for the project among their cards, as Projects.Position is the owner's.
CREATE TABLE dbo.ProjectMembers
(
    ProjectId int          NOT NULL CONSTRAINT FK_ProjectMembers_Projects REFERENCES dbo.Projects (Id) ON DELETE CASCADE,
    UserId    int          NOT NULL CONSTRAINT FK_ProjectMembers_Users REFERENCES dbo.Users (Id) ON DELETE CASCADE,
    Role      nvarchar(20) NOT NULL CONSTRAINT CK_ProjectMembers_Role CHECK (Role IN (N'Editor', N'Viewer')),
    Position  int          NOT NULL CONSTRAINT DF_ProjectMembers_Position DEFAULT 0,
    AddedAt   datetime2(3) NOT NULL,
    CONSTRAINT PK_ProjectMembers PRIMARY KEY (ProjectId, UserId)
);

CREATE INDEX IX_ProjectMembers_UserId ON dbo.ProjectMembers (UserId);

-- Who added an item. Items.OwnerId is the owner of the projects that hold it, and until now that was the same user.
ALTER TABLE dbo.Items ADD CreatedById int NULL CONSTRAINT FK_Items_Users_CreatedBy REFERENCES dbo.Users (Id);

-- The statements run as their own batch, inside this transaction, because the batch around them was compiled
-- before the column existed.
EXEC sys.sp_executesql N'
    UPDATE dbo.Items SET CreatedById = OwnerId;
    ALTER TABLE dbo.Items ALTER COLUMN CreatedById int NOT NULL;';

INSERT INTO dbo.SchemaVersions (Version) VALUES (5);

COMMIT TRANSACTION;