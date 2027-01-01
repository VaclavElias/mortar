-- Mortar schema, version 2: an item can be a subtask of another item.
-- Run it once against a database at version 1. With LocalDB and sqlcmd, from the repository's folder:
--   sqlcmd -S "(localdb)\MSSQLLocalDB" -d Mortar -I -b -i sql\002-subtasks.sql
-- It is one transaction: it applies completely or not at all. Nothing that is there is changed: every item
-- stays an item of its own, with no parent.

SET XACT_ABORT ON;
SET NOCOUNT ON;

-- The computed columns and the key over one of them need this on, and sqlcmd leaves it off unless it is started with -I.
SET QUOTED_IDENTIFIER ON;

IF OBJECT_ID(N'dbo.SchemaVersions') IS NULL
    THROW 50000, N'Schema version 2 needs version 1: dbo.SchemaVersions is missing. Run 001-initial.sql first.', 1;

IF EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 2)
    THROW 50000, N'Schema version 2 is already applied.', 1;

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 1)
    THROW 50000, N'Schema version 2 needs version 1, which is not recorded in dbo.SchemaVersions.', 1;

BEGIN TRANSACTION;

-- ParentId names the item a subtask belongs to, and is null on an item of its own. A subtask is in no project:
-- it is where its parent is, and is seen and changed by whoever sees and changes the parent.
-- Position is a subtask's place under its parent, from the top; two with the same one go by their ids.
-- IsSubtask says whether the row has a parent, and ParentIsSubtask is always 0: they are there for the keys.
-- An item is named together with its owner and with whether it is a subtask (UX_Items_Id_OwnerId_IsSubtask), so
-- that a subtask can be held to a parent of the same owner that is no subtask itself: subtasks are one level
-- deep, and an item that has subtasks cannot be made one. The key to the parent has no cascade, which SQL Server
-- refuses from a table to itself: whoever deletes an item deletes its subtasks in the same statement or before.
-- The columns and their keys are added in one statement, since a later one in this batch could not name them.
ALTER TABLE dbo.Items ADD
    ParentId        int NULL,
    Position        int NOT NULL CONSTRAINT DF_Items_Position DEFAULT 0,
    IsSubtask       AS CAST(CASE WHEN ParentId IS NULL THEN 0 ELSE 1 END AS bit) PERSISTED NOT NULL,
    ParentIsSubtask AS CAST(0 AS bit) PERSISTED NOT NULL,
    CONSTRAINT UX_Items_Id_OwnerId_IsSubtask UNIQUE (Id, OwnerId, IsSubtask),
    CONSTRAINT FK_Items_Items_Parent FOREIGN KEY (ParentId, OwnerId, ParentIsSubtask) REFERENCES dbo.Items (Id, OwnerId, IsSubtask);

-- The subtasks of an item, in their order. It is run as a text of its own for the same reason.
EXEC (N'CREATE INDEX IX_Items_ParentId_Position ON dbo.Items (ParentId, Position) WHERE ParentId IS NOT NULL;');

INSERT INTO dbo.SchemaVersions (Version) VALUES (2);

COMMIT TRANSACTION;