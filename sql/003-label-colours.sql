-- Mortar schema, version 3: a label's colour is one of Mortar's eight colour names, as a project's is.
-- Run once against a database at version 2, for example:
--   sqlcmd -S "(localdb)\MSSQLLocalDB" -d Mortar -I -b -i sql\003-label-colours.sql
-- The script is one batch in one transaction: it applies completely or not at all.

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

IF OBJECT_ID(N'dbo.SchemaVersions') IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 2)
    THROW 50000, N'Schema version 2 is missing: run 002-views-colours-settings.sql first.', 1;

IF EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 3)
    THROW 50000, N'Schema version 3 is already applied.', 1;

BEGIN TRANSACTION;

-- Labels.Colour held the name of a Bootstrap theme until now. The column keeps its type; only the values change.
-- A value that is no theme name becomes slate, the grey one.
UPDATE dbo.Labels
SET Colour = CASE Colour
        WHEN N'primary' THEN N'Leaf'
        WHEN N'accent' THEN N'Canopy'
        WHEN N'success' THEN N'Park'
        WHEN N'danger' THEN N'Ivy'
        WHEN N'warning' THEN N'Plane'
        WHEN N'info' THEN N'Sky'
        WHEN N'brick' THEN N'Brick'
        ELSE N'Slate'
    END;

INSERT INTO dbo.SchemaVersions (Version) VALUES (3);

COMMIT TRANSACTION;