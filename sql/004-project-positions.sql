-- Mortar schema, version 4: a project's place in its owner's order, which the cards page shows.
-- Run once against a database at version 3, for example:
--   sqlcmd -S "(localdb)\MSSQLLocalDB" -d Mortar -I -b -i sql\004-project-positions.sql
-- The script is one batch in one transaction: it applies completely or not at all.

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

IF OBJECT_ID(N'dbo.SchemaVersions') IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 3)
    THROW 50000, N'Schema version 3 is missing: run 003-label-colours.sql first.', 1;

IF EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 4)
    THROW 50000, N'Schema version 4 is already applied.', 1;

BEGIN TRANSACTION;

-- Counted from 1 within an owner's projects. The inbox keeps 0: it is always first and is never moved.
-- The numbers need not be without gaps; a move numbers an owner's projects again.
ALTER TABLE dbo.Projects ADD Position int NOT NULL CONSTRAINT DF_Projects_Position DEFAULT 0;

-- The projects were shown by name until now, so that is the order they start in. The statement runs as its own
-- batch, inside this transaction, because the batch around it was compiled before the column existed.
EXEC sys.sp_executesql N'
    WITH Ordered AS
    (
        SELECT Position, ROW_NUMBER() OVER (PARTITION BY OwnerId ORDER BY Name, Id) AS NewPosition
        FROM dbo.Projects
        WHERE IsInbox = 0
    )
    UPDATE Ordered SET Position = NewPosition;';

INSERT INTO dbo.SchemaVersions (Version) VALUES (4);

COMMIT TRANSACTION;