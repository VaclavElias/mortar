-- Mortar schema, version 6: the invitations to a project.
-- Run once against a database at version 5, for example:
--   sqlcmd -S "(localdb)\MSSQLLocalDB" -d Mortar -I -b -i sql\006-invitations.sql
-- The script is one batch in one transaction: it applies completely or not at all.

SET XACT_ABORT ON;
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

IF OBJECT_ID(N'dbo.SchemaVersions') IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 5)
    THROW 50000, N'Schema version 5 is missing: run 005-sharing.sql first.', 1;

IF EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 6)
    THROW 50000, N'Schema version 6 is already applied.', 1;

BEGIN TRANSACTION;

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

INSERT INTO dbo.SchemaVersions (Version) VALUES (6);

COMMIT TRANSACTION;