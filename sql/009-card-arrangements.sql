-- Mortar schema, version 9: where each user put the cards, by view and by number of columns.
-- Run once against a database at version 8, for example:
--   sqlcmd -S "(localdb)\MSSQLLocalDB" -d Mortar -I -b -i sql\009-card-arrangements.sql
-- The script is one batch in one transaction: it applies completely or not at all.
-- It takes away Projects.Position and ProjectMembers.Position, which the application before reads and writes:
-- stop that application, run the script and start the new one together.
-- It uses STRING_AGG and OPENJSON: SQL Server 2017 or later, and a database at compatibility level 130 or higher.

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

IF OBJECT_ID(N'dbo.SchemaVersions') IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 8)
    THROW 50000, N'Schema version 8 is missing: run 008-item-version.sql first.', 1;

IF EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 9)
    THROW 50000, N'Schema version 9 is already applied.', 1;

BEGIN TRANSACTION;

-- An arrangement is the cards of one view, or of all the cards where ViewId is null, set out in ColumnCount columns.
-- Columns holds the columns from left to right as JSON, each with the ids of its projects from the top:
-- [[1,7],[3],[],[9]]. An id whose project is gone or not shown is passed over when the row is read, so nothing
-- here has to follow a project that is deleted, left or taken out of a view.
-- The row with no ColumnCount is the user's default order, one list: the order the cards are dealt in wherever
-- the user arranged nothing. Version changes with every write, and a move is stored only over the row it read.
CREATE TABLE dbo.CardArrangements
(
    Id          int IDENTITY(1,1) NOT NULL CONSTRAINT PK_CardArrangements PRIMARY KEY,
    UserId      int               NOT NULL CONSTRAINT FK_CardArrangements_Users REFERENCES dbo.Users (Id) ON DELETE CASCADE,
    ViewId      int               NULL CONSTRAINT FK_CardArrangements_Views REFERENCES dbo.Views (Id) ON DELETE CASCADE,
    ColumnCount int               NULL CONSTRAINT CK_CardArrangements_ColumnCount CHECK (ColumnCount BETWEEN 1 AND 12),
    Columns     nvarchar(max)     NOT NULL,
    ChangedAt   datetime2(3)      NOT NULL,
    Version     rowversion        NOT NULL,
    CONSTRAINT CK_CardArrangements_DefaultOrder CHECK (ColumnCount IS NOT NULL OR ViewId IS NULL)
);

-- One arrangement for a user, a view and a number of columns, all the cards included, and one default order for
-- a user: in a unique index a null counts as a value like any other.
CREATE UNIQUE INDEX UX_CardArrangements_UserId_ViewId_ColumnCount ON dbo.CardArrangements (UserId, ViewId, ColumnCount);

CREATE INDEX IX_CardArrangements_ViewId ON dbo.CardArrangements (ViewId);

-- Every user's cards as the cards page orders them until now: the inbox, then the user's own projects and those
-- shared with the user by the place each has, and of two with the same place the one that was made first.
DECLARE @Cards TABLE
(
    UserId    int NOT NULL,
    ProjectId int NOT NULL,
    IsInbox   bit NOT NULL,
    Position  int NOT NULL,
    PRIMARY KEY (UserId, ProjectId)
);

-- The places are read in a batch of their own, so that this one still compiles once the two columns are gone
-- and a second run is refused by the check above, not by a column that is missing.
INSERT INTO @Cards (UserId, ProjectId, IsInbox, Position)
EXEC sys.sp_executesql N'
    SELECT project.OwnerId, project.Id, project.IsInbox, project.Position
    FROM dbo.Projects AS project
    UNION ALL
    SELECT member.UserId, project.Id, project.IsInbox, member.Position
    FROM dbo.ProjectMembers AS member
    JOIN dbo.Projects AS project ON project.Id = member.ProjectId
    WHERE project.OwnerId <> member.UserId;';

INSERT INTO dbo.CardArrangements (UserId, ViewId, ColumnCount, Columns, ChangedAt)
SELECT card.UserId,
       NULL,
       NULL,
       CONCAT(N'[[', STRING_AGG(CONVERT(nvarchar(max), card.ProjectId), N',') WITHIN GROUP (ORDER BY card.IsInbox DESC, card.Position, card.ProjectId), N']]'),
       SYSUTCDATETIME()
FROM @Cards AS card
GROUP BY card.UserId;

-- What was written is read back and compared with the cards, place by place and both ways, before the two columns go.
DECLARE @Written TABLE
(
    UserId    int NOT NULL,
    ProjectId int NOT NULL,
    Place     int NOT NULL
);

INSERT INTO @Written (UserId, ProjectId, Place)
SELECT arrangement.UserId, CONVERT(int, entry.[value]), CONVERT(int, entry.[key])
FROM dbo.CardArrangements AS arrangement
CROSS APPLY OPENJSON(arrangement.Columns, N'$[0]') AS entry
WHERE arrangement.ColumnCount IS NULL;

DECLARE @Expected TABLE
(
    UserId    int NOT NULL,
    ProjectId int NOT NULL,
    Place     int NOT NULL
);

INSERT INTO @Expected (UserId, ProjectId, Place)
SELECT card.UserId, card.ProjectId, ROW_NUMBER() OVER (PARTITION BY card.UserId ORDER BY card.IsInbox DESC, card.Position, card.ProjectId) - 1
FROM @Cards AS card;

IF EXISTS (SELECT UserId, ProjectId, Place FROM @Expected EXCEPT SELECT UserId, ProjectId, Place FROM @Written)
    OR EXISTS (SELECT UserId, ProjectId, Place FROM @Written EXCEPT SELECT UserId, ProjectId, Place FROM @Expected)
    THROW 50000, N'The default order that was written is not the order the cards are in: nothing was changed.', 1;

ALTER TABLE dbo.Projects DROP CONSTRAINT DF_Projects_Position;
ALTER TABLE dbo.Projects DROP COLUMN Position;

ALTER TABLE dbo.ProjectMembers DROP CONSTRAINT DF_ProjectMembers_Position;
ALTER TABLE dbo.ProjectMembers DROP COLUMN Position;

INSERT INTO dbo.SchemaVersions (Version) VALUES (9);

COMMIT TRANSACTION;