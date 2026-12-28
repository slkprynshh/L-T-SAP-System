-- ============================================================================
-- Shakti - Optimistic Concurrency Migration (Idempotent & Non-Destructive)
-- Adds RowVersion ROWVERSION NOT NULL to Master Data tables so concurrent
-- edits by two admins cannot silently overwrite each other.
-- ============================================================================
USE [SAPAuthorizationDB];
GO

IF COL_LENGTH(N'dbo.Company', N'RowVersion') IS NULL
    ALTER TABLE dbo.Company ADD RowVersion ROWVERSION NOT NULL;
IF COL_LENGTH(N'dbo.SAPModule', N'RowVersion') IS NULL
    ALTER TABLE dbo.SAPModule ADD RowVersion ROWVERSION NOT NULL;
IF COL_LENGTH(N'dbo.Process', N'RowVersion') IS NULL
    ALTER TABLE dbo.Process ADD RowVersion ROWVERSION NOT NULL;
IF COL_LENGTH(N'dbo.PowerUser', N'RowVersion') IS NULL
    ALTER TABLE dbo.PowerUser ADD RowVersion ROWVERSION NOT NULL;
IF COL_LENGTH(N'dbo.HODAssignment', N'RowVersion') IS NULL
    ALTER TABLE dbo.HODAssignment ADD RowVersion ROWVERSION NOT NULL;
GO
