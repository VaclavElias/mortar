-- Mortar schema, version 11: an item says when it was done and when it was archived, and ItemLabels is gone.
-- Run once against a database at version 10, for example:
--   sqlcmd -S "(localdb)\MSSQLLocalDB" -d Mortar -I -b -i sql\011-item-times.sql
-- The script is one batch in one transaction: it applies completely or not at all.
-- It takes away Items.IsDone and Items.IsArchived, which the application before reads and writes: stop that
-- application, run the script and start the new one together.
-- It also drops ItemLabels, which script 010 copied into ItemProjectLabels and left to compare with. Nothing has
-- read or written it since, so a label put on or taken off after script 010 is not in it: it is no way back.

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

IF OBJECT_ID(N'dbo.SchemaVersions') IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 10)
    THROW 50000, N'Schema version 10 is missing: run 010-item-placements.sql first.', 1;

IF EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 11)
    THROW 50000, N'Schema version 11 is already applied.', 1;

BEGIN TRANSACTION;

-- When the item was marked done and when it was archived, each null while it is not. They take the place of the
-- two yes-or-no columns: an item is done while DoneAt holds a time, and archived while ArchivedAt does.
ALTER TABLE dbo.Items ADD DoneAt datetime2(3) NULL, ArchivedAt datetime2(3) NULL;

-- Nobody wrote down when an item was ticked or archived, so one that is gets the time of its last change, the
-- nearest there is. What was written is held against the two columns before they go.
-- The statements run as a batch of their own, inside this transaction: the batch around them was compiled before
-- the new columns existed, and must still compile once the old ones are gone, so that a second run is refused by
-- the check above and not by a column that is missing.
EXEC sys.sp_executesql N'
    UPDATE dbo.Items
    SET DoneAt = CASE WHEN IsDone = 1 THEN UpdatedAt END,
        ArchivedAt = CASE WHEN IsArchived = 1 THEN UpdatedAt END;

    IF EXISTS (SELECT 1
               FROM dbo.Items
               WHERE IsDone <> CASE WHEN DoneAt IS NULL THEN 0 ELSE 1 END
                  OR IsArchived <> CASE WHEN ArchivedAt IS NULL THEN 0 ELSE 1 END)
        THROW 50000, N''The times that were written do not say what IsDone and IsArchived say: nothing was changed.'', 1;';

-- The index of script 001 names IsArchived, and each of the two columns has a default: they go with the columns.
DROP INDEX IX_Items_OwnerId_IsArchived ON dbo.Items;

ALTER TABLE dbo.Items DROP CONSTRAINT DF_Items_IsDone, DF_Items_IsArchived;
ALTER TABLE dbo.Items DROP COLUMN IsDone, IsArchived;

-- The index again, on the time: a user's lists leave the archived items out, and the archive is the rest.
CREATE INDEX IX_Items_OwnerId_ArchivedAt ON dbo.Items (OwnerId, ArchivedAt);

DROP TABLE dbo.ItemLabels;

INSERT INTO dbo.SchemaVersions (Version) VALUES (11);

COMMIT TRANSACTION;