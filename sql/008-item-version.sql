-- Mortar schema, version 8: an item's row has a version.
-- Run once against a database at version 7, for example:
--   sqlcmd -S "(localdb)\MSSQLLocalDB" -d Mortar -I -b -i sql\008-item-version.sql
-- The script is one batch in one transaction: it applies completely or not at all.
-- It only adds a column that the database fills by itself, so the application of version 7 still runs against
-- the database afterwards. The application that saves a title and its notes each by itself needs the column.

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

IF OBJECT_ID(N'dbo.SchemaVersions') IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 7)
    THROW 50000, N'Schema version 7 is missing: run 007-item-stars.sql first.', 1;

IF EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 8)
    THROW 50000, N'Schema version 8 is already applied.', 1;

BEGIN TRANSACTION;

-- The database gives the row a new value with every write to it. A save of the title or the notes reads it with
-- the text and writes only while it is still the same, so it never overwrites a change it has not seen.
ALTER TABLE dbo.Items ADD Version rowversion NOT NULL;

INSERT INTO dbo.SchemaVersions (Version) VALUES (8);

COMMIT TRANSACTION;