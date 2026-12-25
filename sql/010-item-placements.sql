-- Mortar schema, version 10: an item's place in a project names their owner, and a label is put on an item in a project.
-- Run once against a database at version 9, for example:
--   sqlcmd -S "(localdb)\MSSQLLocalDB" -d Mortar -I -b -i sql\010-item-placements.sql
-- The script is one batch in one transaction: it applies completely or not at all.
-- Stop the application before, run the script and start the new one together: the application before writes no
-- ItemProjects.OwnerId, which every placement needs from here on, and puts its labels in ItemLabels, which the
-- new one does not read.
-- ItemLabels is copied and left as it is, to compare with; a later script drops it. Once the new application has
-- written, it is no way back: what is put on or taken off after this script is in ItemProjectLabels alone.

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

IF OBJECT_ID(N'dbo.SchemaVersions') IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 9)
    THROW 50000, N'Schema version 9 is missing: run 009-card-arrangements.sql first.', 1;

IF EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 10)
    THROW 50000, N'Schema version 10 is already applied.', 1;

BEGIN TRANSACTION;

-- What the keys below would refuse is looked for first, so that the message says what is wrong. Until now only
-- the application kept an item among its owner's projects and a label on an item of the label's project.
-- The rows are listed by the query of each check, with SELECT * in the place of SELECT 1.
IF EXISTS (SELECT 1
           FROM dbo.ItemProjects AS placement
           JOIN dbo.Items AS item ON item.Id = placement.ItemId
           JOIN dbo.Projects AS project ON project.Id = placement.ProjectId
           WHERE item.OwnerId <> project.OwnerId)
    THROW 50000, N'An item is in a project of another owner than its own: nothing was changed. Take it out of that project, or delete the row of ItemProjects, and run the script again.', 1;

IF EXISTS (SELECT 1
           FROM dbo.ItemLabels AS itemLabel
           JOIN dbo.Labels AS label ON label.Id = itemLabel.LabelId
           WHERE NOT EXISTS (SELECT 1 FROM dbo.ItemProjects AS placement WHERE placement.ItemId = itemLabel.ItemId AND placement.ProjectId = label.ProjectId))
    THROW 50000, N'A label is on an item that is not in the label''s project: nothing was changed. Take the label off, or delete the row of ItemLabels, and run the script again.', 1;

-- An item and a project are each named together with their owner, and a label together with its project, so
-- that a row which names both can be held to them by a key.
ALTER TABLE dbo.Items ADD CONSTRAINT UX_Items_Id_OwnerId UNIQUE (Id, OwnerId);
ALTER TABLE dbo.Projects ADD CONSTRAINT UX_Projects_Id_OwnerId UNIQUE (Id, OwnerId);
ALTER TABLE dbo.Labels ADD CONSTRAINT UX_Labels_ProjectId_Id UNIQUE (ProjectId, Id);

-- A placement says whose the item and the project are, and its two keys say that it is the same owner: an item
-- is only in its owner's projects. It still goes with its item and with its project.
ALTER TABLE dbo.ItemProjects ADD OwnerId int NULL;

-- The statements run as their own batch, inside this transaction, because the batch around them was compiled
-- before the column existed.
EXEC sys.sp_executesql N'
    UPDATE placement
    SET OwnerId = item.OwnerId
    FROM dbo.ItemProjects AS placement
    JOIN dbo.Items AS item ON item.Id = placement.ItemId;

    ALTER TABLE dbo.ItemProjects ALTER COLUMN OwnerId int NOT NULL;

    ALTER TABLE dbo.ItemProjects DROP CONSTRAINT FK_ItemProjects_Items, FK_ItemProjects_Projects;

    ALTER TABLE dbo.ItemProjects ADD
        CONSTRAINT FK_ItemProjects_Items FOREIGN KEY (ItemId, OwnerId) REFERENCES dbo.Items (Id, OwnerId) ON DELETE CASCADE,
        CONSTRAINT FK_ItemProjects_Projects FOREIGN KEY (ProjectId, OwnerId) REFERENCES dbo.Projects (Id, OwnerId) ON DELETE CASCADE;';

-- A label on an item, in one of the item's projects. The first key says that the item is in the project, and the
-- label goes with the placement; the second says that the label is that project's. It has no cascade: SQL Server
-- refuses a second way from a project to a row here, so a label is taken off its items before it is deleted.
CREATE TABLE dbo.ItemProjectLabels
(
    ItemId    int NOT NULL,
    ProjectId int NOT NULL,
    LabelId   int NOT NULL,
    CONSTRAINT PK_ItemProjectLabels PRIMARY KEY (ItemId, ProjectId, LabelId),
    CONSTRAINT FK_ItemProjectLabels_ItemProjects FOREIGN KEY (ItemId, ProjectId) REFERENCES dbo.ItemProjects (ItemId, ProjectId) ON DELETE CASCADE,
    CONSTRAINT FK_ItemProjectLabels_Labels FOREIGN KEY (ProjectId, LabelId) REFERENCES dbo.Labels (ProjectId, Id)
);

CREATE INDEX IX_ItemProjectLabels_LabelId_ProjectId ON dbo.ItemProjectLabels (LabelId, ProjectId);

-- Every label that is on an item, in the project the label belongs to: a label put on in Home DIY stays there
-- although Shopping has one of the same name.
INSERT INTO dbo.ItemProjectLabels (ItemId, ProjectId, LabelId)
SELECT itemLabel.ItemId, label.ProjectId, itemLabel.LabelId
FROM dbo.ItemLabels AS itemLabel
JOIN dbo.Labels AS label ON label.Id = itemLabel.LabelId;

-- What was written is compared with what was there, both ways, before anything is kept.
IF (SELECT COUNT(*) FROM dbo.ItemProjectLabels) <> (SELECT COUNT(*) FROM dbo.ItemLabels)
    OR EXISTS (SELECT itemLabel.ItemId, label.ProjectId, itemLabel.LabelId
               FROM dbo.ItemLabels AS itemLabel
               JOIN dbo.Labels AS label ON label.Id = itemLabel.LabelId
               EXCEPT
               SELECT ItemId, ProjectId, LabelId FROM dbo.ItemProjectLabels)
    OR EXISTS (SELECT ItemId, ProjectId, LabelId FROM dbo.ItemProjectLabels
               EXCEPT
               SELECT itemLabel.ItemId, label.ProjectId, itemLabel.LabelId
               FROM dbo.ItemLabels AS itemLabel
               JOIN dbo.Labels AS label ON label.Id = itemLabel.LabelId)
    THROW 50000, N'The labels on the items are not what ItemLabels says: nothing was changed.', 1;

INSERT INTO dbo.SchemaVersions (Version) VALUES (10);

COMMIT TRANSACTION;