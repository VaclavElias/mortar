-- Mortar schema, version 1: users, projects, labels, items and the Data Protection key store.
-- Run once against an empty database, for example:
--   sqlcmd -S "(localdb)\MSSQLLocalDB" -d Mortar -b -i sql\001-initial.sql
-- The script is one batch in one transaction: it applies completely or not at all.

SET XACT_ABORT ON;
SET NOCOUNT ON;

-- The filtered index needs this on, and sqlcmd leaves it off unless it is started with -I.
SET QUOTED_IDENTIFIER ON;

IF OBJECT_ID(N'dbo.SchemaVersions') IS NOT NULL
    THROW 50000, N'Schema version 1 is already applied: dbo.SchemaVersions exists.', 1;

BEGIN TRANSACTION;

CREATE TABLE dbo.SchemaVersions
(
    Version   int          NOT NULL CONSTRAINT PK_SchemaVersions PRIMARY KEY,
    AppliedAt datetime2(3) NOT NULL CONSTRAINT DF_SchemaVersions_AppliedAt DEFAULT SYSUTCDATETIME()
);

CREATE TABLE dbo.Users
(
    Id          int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    DisplayName nvarchar(200)     NOT NULL,
    Email       nvarchar(320)     NOT NULL,
    AvatarUrl   nvarchar(2000)    NULL,
    CreatedAt   datetime2(3)      NOT NULL
);

-- One row per external sign-in; the key is the provider's own subject, never the email address.
CREATE TABLE dbo.UserLogins
(
    Provider    nvarchar(50)  NOT NULL,
    ProviderKey nvarchar(200) NOT NULL,
    UserId      int           NOT NULL CONSTRAINT FK_UserLogins_Users REFERENCES dbo.Users (Id) ON DELETE CASCADE,
    CONSTRAINT PK_UserLogins PRIMARY KEY (Provider, ProviderKey)
);

CREATE INDEX IX_UserLogins_UserId ON dbo.UserLogins (UserId);

CREATE TABLE dbo.Projects
(
    Id        int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Projects PRIMARY KEY,
    OwnerId   int               NOT NULL CONSTRAINT FK_Projects_Users REFERENCES dbo.Users (Id),
    Name      nvarchar(200)     NOT NULL,
    IsInbox   bit               NOT NULL CONSTRAINT DF_Projects_IsInbox DEFAULT 0,
    CreatedAt datetime2(3)      NOT NULL
);

CREATE INDEX IX_Projects_OwnerId ON dbo.Projects (OwnerId);

-- Every user has exactly one inbox; the service creates it, this index refuses a second.
CREATE UNIQUE INDEX UX_Projects_OwnerId_Inbox ON dbo.Projects (OwnerId) WHERE IsInbox = 1;

CREATE TABLE dbo.Labels
(
    Id        int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Labels PRIMARY KEY,
    ProjectId int               NOT NULL CONSTRAINT FK_Labels_Projects REFERENCES dbo.Projects (Id) ON DELETE CASCADE,
    Name      nvarchar(100)     NOT NULL,
    Colour    nvarchar(20)      NOT NULL,
    CONSTRAINT UX_Labels_ProjectId_Name UNIQUE (ProjectId, Name)
);

CREATE TABLE dbo.Items
(
    Id         int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Items PRIMARY KEY,
    OwnerId    int               NOT NULL CONSTRAINT FK_Items_Users REFERENCES dbo.Users (Id),
    Title      nvarchar(500)     NOT NULL,
    Body       nvarchar(max)     NOT NULL CONSTRAINT DF_Items_Body DEFAULT N'',
    IsDone     bit               NOT NULL CONSTRAINT DF_Items_IsDone DEFAULT 0,
    IsStarred  bit               NOT NULL CONSTRAINT DF_Items_IsStarred DEFAULT 0,
    IsArchived bit               NOT NULL CONSTRAINT DF_Items_IsArchived DEFAULT 0,
    CreatedAt  datetime2(3)      NOT NULL,
    UpdatedAt  datetime2(3)      NOT NULL
);

CREATE INDEX IX_Items_OwnerId_IsArchived ON dbo.Items (OwnerId, IsArchived);

CREATE TABLE dbo.ItemProjects
(
    ItemId    int NOT NULL CONSTRAINT FK_ItemProjects_Items REFERENCES dbo.Items (Id) ON DELETE CASCADE,
    ProjectId int NOT NULL CONSTRAINT FK_ItemProjects_Projects REFERENCES dbo.Projects (Id) ON DELETE CASCADE,
    CONSTRAINT PK_ItemProjects PRIMARY KEY (ItemId, ProjectId)
);

CREATE INDEX IX_ItemProjects_ProjectId ON dbo.ItemProjects (ProjectId);

CREATE TABLE dbo.ItemLabels
(
    ItemId  int NOT NULL CONSTRAINT FK_ItemLabels_Items REFERENCES dbo.Items (Id) ON DELETE CASCADE,
    LabelId int NOT NULL CONSTRAINT FK_ItemLabels_Labels REFERENCES dbo.Labels (Id) ON DELETE CASCADE,
    CONSTRAINT PK_ItemLabels PRIMARY KEY (ItemId, LabelId)
);

CREATE INDEX IX_ItemLabels_LabelId ON dbo.ItemLabels (LabelId);

-- ASP.NET Core Data Protection keys, in the shape its EF Core key store expects.
CREATE TABLE dbo.DataProtectionKeys
(
    Id           int IDENTITY(1,1) NOT NULL CONSTRAINT PK_DataProtectionKeys PRIMARY KEY,
    FriendlyName nvarchar(max)     NULL,
    Xml          nvarchar(max)     NULL
);

INSERT INTO dbo.SchemaVersions (Version) VALUES (1);

COMMIT TRANSACTION;