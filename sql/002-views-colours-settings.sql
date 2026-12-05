-- Mortar schema, version 2: views that group projects, a colour per project and a user's settings.
-- Run once against a database at version 1, for example:
--   sqlcmd -S "(localdb)\MSSQLLocalDB" -d Mortar -I -b -i sql\002-views-colours-settings.sql
-- The script is one batch in one transaction: it applies completely or not at all.

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

IF OBJECT_ID(N'dbo.SchemaVersions') IS NULL
    THROW 50000, N'Schema version 1 is missing: run 001-initial.sql first.', 1;

IF EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 2)
    THROW 50000, N'Schema version 2 is already applied.', 1;

BEGIN TRANSACTION;

-- One of Mortar's eight colour names (leaf, canopy, park, ivy, plane, sky, slate, brick), or none.
ALTER TABLE dbo.Projects ADD Colour nvarchar(20) NULL;

-- The user's settings as one JSON object, so a new setting needs no script.
ALTER TABLE dbo.Users ADD Settings nvarchar(max) NOT NULL CONSTRAINT DF_Users_Settings DEFAULT N'{}';

-- A named set of projects, shown together on the cards page.
CREATE TABLE dbo.Views
(
    Id      int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Views PRIMARY KEY,
    OwnerId int               NOT NULL CONSTRAINT FK_Views_Users REFERENCES dbo.Users (Id),
    Name    nvarchar(100)     NOT NULL
);

CREATE INDEX IX_Views_OwnerId ON dbo.Views (OwnerId);

CREATE TABLE dbo.ViewProjects
(
    ViewId    int NOT NULL CONSTRAINT FK_ViewProjects_Views REFERENCES dbo.Views (Id) ON DELETE CASCADE,
    ProjectId int NOT NULL CONSTRAINT FK_ViewProjects_Projects REFERENCES dbo.Projects (Id) ON DELETE CASCADE,
    CONSTRAINT PK_ViewProjects PRIMARY KEY (ViewId, ProjectId)
);

CREATE INDEX IX_ViewProjects_ProjectId ON dbo.ViewProjects (ProjectId);

INSERT INTO dbo.SchemaVersions (Version) VALUES (2);

COMMIT TRANSACTION;