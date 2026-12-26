-- Mortar schema, version 1: everything Mortar keeps, as one script.
-- Run it once against an empty database. With LocalDB and sqlcmd, from the repository's folder:
--   sqlcmd -S "(localdb)\MSSQLLocalDB" -Q "CREATE DATABASE Mortar"
--   sqlcmd -S "(localdb)\MSSQLLocalDB" -d Mortar -I -b -i sql\001-initial.sql
-- Any tool that runs SQL does as well: the script is one batch, with no GO in it.
-- It is one transaction: it applies completely or not at all.
-- A later change to the schema is the next numbered script, run once and in its order against a database that
-- this one built. Each records its number in SchemaVersions and refuses a second run.

SET XACT_ABORT ON;
SET NOCOUNT ON;

-- The filtered index needs this on, and sqlcmd leaves it off unless it is started with -I.
SET QUOTED_IDENTIFIER ON;

IF OBJECT_ID(N'dbo.SchemaVersions') IS NOT NULL
    THROW 50000, N'Schema version 1 is already applied: dbo.SchemaVersions exists.', 1;

BEGIN TRANSACTION;

-- The scripts that were run against the database, each by its number.
CREATE TABLE dbo.SchemaVersions
(
    Version   int          NOT NULL CONSTRAINT PK_SchemaVersions PRIMARY KEY,
    AppliedAt datetime2(3) NOT NULL CONSTRAINT DF_SchemaVersions_AppliedAt DEFAULT SYSUTCDATETIME()
);

-- Settings is the user's settings as one JSON object, so a new setting needs no script.
CREATE TABLE dbo.Users
(
    Id          int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    DisplayName nvarchar(200)     NOT NULL,
    Email       nvarchar(320)     NOT NULL,
    AvatarUrl   nvarchar(2000)    NULL,
    CreatedAt   datetime2(3)      NOT NULL,
    Settings    nvarchar(max)     NOT NULL CONSTRAINT DF_Users_Settings DEFAULT N'{}'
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

-- Colour is the name of one of Mortar's colours, or none.
-- A project is named together with its owner (UX_Projects_Id_OwnerId), so that a row which names both can be
-- held to them by a key, as a row of ItemProjects is.
CREATE TABLE dbo.Projects
(
    Id        int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Projects PRIMARY KEY,
    OwnerId   int               NOT NULL CONSTRAINT FK_Projects_Users REFERENCES dbo.Users (Id),
    Name      nvarchar(200)     NOT NULL,
    Colour    nvarchar(20)      NULL,
    IsInbox   bit               NOT NULL CONSTRAINT DF_Projects_IsInbox DEFAULT 0,
    CreatedAt datetime2(3)      NOT NULL,
    CONSTRAINT UX_Projects_Id_OwnerId UNIQUE (Id, OwnerId)
);

CREATE INDEX IX_Projects_OwnerId ON dbo.Projects (OwnerId);

-- Every user has exactly one inbox; the service creates it, this index refuses a second.
CREATE UNIQUE INDEX UX_Projects_OwnerId_Inbox ON dbo.Projects (OwnerId) WHERE IsInbox = 1;

-- The users a project is shared with. Its owner stays Projects.OwnerId and has no row here.
CREATE TABLE dbo.ProjectMembers
(
    ProjectId int          NOT NULL CONSTRAINT FK_ProjectMembers_Projects REFERENCES dbo.Projects (Id) ON DELETE CASCADE,
    UserId    int          NOT NULL CONSTRAINT FK_ProjectMembers_Users REFERENCES dbo.Users (Id) ON DELETE CASCADE,
    Role      nvarchar(20) NOT NULL CONSTRAINT CK_ProjectMembers_Role CHECK (Role IN (N'Editor', N'Viewer')),
    AddedAt   datetime2(3) NOT NULL,
    CONSTRAINT PK_ProjectMembers PRIMARY KEY (ProjectId, UserId)
);

CREATE INDEX IX_ProjectMembers_UserId ON dbo.ProjectMembers (UserId);

-- A link the owner of a project hands to somebody, who becomes a member in the given role by accepting it.
-- Only the SHA-256 hash of the link's token is kept, so the table gives nobody a link that works.
-- An invitation that is accepted or taken back is deleted; one past ExpiresAt is refused.
CREATE TABLE dbo.ProjectInvitations
(
    Id        int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ProjectInvitations PRIMARY KEY,
    ProjectId int               NOT NULL CONSTRAINT FK_ProjectInvitations_Projects REFERENCES dbo.Projects (Id) ON DELETE CASCADE,
    TokenHash binary(32)        NOT NULL CONSTRAINT UX_ProjectInvitations_TokenHash UNIQUE,
    Role      nvarchar(20)      NOT NULL CONSTRAINT CK_ProjectInvitations_Role CHECK (Role IN (N'Editor', N'Viewer')),
    CreatedAt datetime2(3)      NOT NULL,
    ExpiresAt datetime2(3)      NOT NULL
);

CREATE INDEX IX_ProjectInvitations_ProjectId ON dbo.ProjectInvitations (ProjectId);

-- A label belongs to one project, and its colour is the name of one of Mortar's colours.
-- It is named together with its project (UX_Labels_ProjectId_Id), so that a row of ItemProjectLabels can be held
-- to both by a key.
CREATE TABLE dbo.Labels
(
    Id        int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Labels PRIMARY KEY,
    ProjectId int               NOT NULL CONSTRAINT FK_Labels_Projects REFERENCES dbo.Projects (Id) ON DELETE CASCADE,
    Name      nvarchar(100)     NOT NULL,
    Colour    nvarchar(20)      NOT NULL,
    CONSTRAINT UX_Labels_ProjectId_Name UNIQUE (ProjectId, Name),
    CONSTRAINT UX_Labels_ProjectId_Id UNIQUE (ProjectId, Id)
);

-- OwnerId is the owner of the projects that hold the item, and CreatedById who added it: in a shared project
-- they can be two users.
-- DoneAt and ArchivedAt say when the item was marked done and when it was archived, each null while it is not.
-- The database gives Version a new value with every write to the row. A save of the title or the notes reads it
-- with the text and writes only while it is still the same, so it never overwrites a change it has not seen.
-- An item is named together with its owner (UX_Items_Id_OwnerId), as a project is.
CREATE TABLE dbo.Items
(
    Id          int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Items PRIMARY KEY,
    OwnerId     int               NOT NULL CONSTRAINT FK_Items_Users REFERENCES dbo.Users (Id),
    CreatedById int               NOT NULL CONSTRAINT FK_Items_Users_CreatedBy REFERENCES dbo.Users (Id),
    Title       nvarchar(500)     NOT NULL,
    Body        nvarchar(max)     NOT NULL CONSTRAINT DF_Items_Body DEFAULT N'',
    DoneAt      datetime2(3)      NULL,
    ArchivedAt  datetime2(3)      NULL,
    CreatedAt   datetime2(3)      NOT NULL,
    UpdatedAt   datetime2(3)      NOT NULL,
    Version     rowversion        NOT NULL,
    CONSTRAINT UX_Items_Id_OwnerId UNIQUE (Id, OwnerId)
);

-- A user's lists leave the archived items out, and the archive is the rest.
CREATE INDEX IX_Items_OwnerId_ArchivedAt ON dbo.Items (OwnerId, ArchivedAt);

-- Where an item is: one row for each project that holds it. A place says whose the item and the project are,
-- and its two keys say that it is the same owner: an item is only in its owner's projects. It goes with its item
-- and with its project.
CREATE TABLE dbo.ItemProjects
(
    ItemId    int NOT NULL,
    ProjectId int NOT NULL,
    OwnerId   int NOT NULL,
    CONSTRAINT PK_ItemProjects PRIMARY KEY (ItemId, ProjectId),
    CONSTRAINT FK_ItemProjects_Items FOREIGN KEY (ItemId, OwnerId) REFERENCES dbo.Items (Id, OwnerId) ON DELETE CASCADE,
    CONSTRAINT FK_ItemProjects_Projects FOREIGN KEY (ProjectId, OwnerId) REFERENCES dbo.Projects (Id, OwnerId) ON DELETE CASCADE
);

CREATE INDEX IX_ItemProjects_ProjectId ON dbo.ItemProjects (ProjectId);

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

-- Who starred which item. Everybody who sees an item stars it for themselves, and nobody sees another's star.
CREATE TABLE dbo.ItemStars
(
    ItemId int NOT NULL CONSTRAINT FK_ItemStars_Items REFERENCES dbo.Items (Id) ON DELETE CASCADE,
    UserId int NOT NULL CONSTRAINT FK_ItemStars_Users REFERENCES dbo.Users (Id) ON DELETE CASCADE,
    CONSTRAINT PK_ItemStars PRIMARY KEY (ItemId, UserId)
);

CREATE INDEX IX_ItemStars_UserId ON dbo.ItemStars (UserId);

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

-- Where each user put the cards. An arrangement is the cards of one view, or of all the cards where ViewId is
-- null, set out in ColumnCount columns.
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

-- ASP.NET Core Data Protection keys, in the shape its EF Core key store expects.
CREATE TABLE dbo.DataProtectionKeys
(
    Id           int IDENTITY(1,1) NOT NULL CONSTRAINT PK_DataProtectionKeys PRIMARY KEY,
    FriendlyName nvarchar(max)     NULL,
    Xml          nvarchar(max)     NULL
);

INSERT INTO dbo.SchemaVersions (Version) VALUES (1);

COMMIT TRANSACTION;