-- ============================================================================
-- Shakti - SAP Authorization Request System
-- Database: SAPAuthorizationDB (Microsoft SQL Server)
-- Organization: Larsen & Toubro Limited (L&T Energy - CarbonLite Solutions)
--
-- Exact 12-table relational schema enforcing all project rules:
--   * Uses PsNo consistently for all employee personnel references
--   * No EmployeeID / EmployeeNo / PSID columns
--   * No ProcessLevel column
--   * No separate email-related database tables
--   * SAP authorization fields are NVARCHAR(500) to preserve leading zeros
--   * Composite FKs guarantee Company->Unit and SAPModule->Process integrity
--   * Filtered unique indexes guarantee 1 active Power User per Process and
--     1 active HOD per (CompanyID, UnitID, DepartmentID)
--   * Non-destructive: uses IF OBJECT_ID ... IS NULL checks
--   * Does NOT insert fake production employee or recipient records
-- ============================================================================

IF DB_ID(N'SAPAuthorizationDB') IS NULL
BEGIN
    CREATE DATABASE [SAPAuthorizationDB];
END
GO

USE [SAPAuthorizationDB];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Company
IF OBJECT_ID(N'dbo.Company', N'U') IS NULL
CREATE TABLE dbo.Company (
    CompanyID    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Company PRIMARY KEY,
    CompanyCode  NVARCHAR(50)      NOT NULL CONSTRAINT UQ_Company_CompanyCode UNIQUE,
    CompanyName  NVARCHAR(200)     NOT NULL,
    IsActive     BIT               NOT NULL CONSTRAINT DF_Company_IsActive DEFAULT (1),
    CreatedDate  DATETIME2(3)      NOT NULL CONSTRAINT DF_Company_CreatedDate DEFAULT (SYSUTCDATETIME())
);
GO

-- 2. SAPModule
IF OBJECT_ID(N'dbo.SAPModule', N'U') IS NULL
CREATE TABLE dbo.SAPModule (
    ModuleID     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SAPModule PRIMARY KEY,
    ModuleCode   NVARCHAR(50)      NOT NULL CONSTRAINT UQ_SAPModule_ModuleCode UNIQUE,
    ModuleName   NVARCHAR(150)     NOT NULL,
    IsActive     BIT               NOT NULL CONSTRAINT DF_SAPModule_IsActive DEFAULT (1),
    CreatedDate  DATETIME2(3)      NOT NULL CONSTRAINT DF_SAPModule_CreatedDate DEFAULT (SYSUTCDATETIME())
);
GO

-- 3. RequestType
IF OBJECT_ID(N'dbo.RequestType', N'U') IS NULL
CREATE TABLE dbo.RequestType (
    RequestTypeID    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RequestType PRIMARY KEY,
    RequestTypeCode  NVARCHAR(50)      NOT NULL CONSTRAINT UQ_RequestType_RequestTypeCode UNIQUE,
    RequestTypeName  NVARCHAR(150)     NOT NULL,
    IsActive         BIT               NOT NULL CONSTRAINT DF_RequestType_IsActive DEFAULT (1),
    CreatedDate      DATETIME2(3)      NOT NULL CONSTRAINT DF_RequestType_CreatedDate DEFAULT (SYSUTCDATETIME())
);
GO

-- 4. Department
IF OBJECT_ID(N'dbo.Department', N'U') IS NULL
CREATE TABLE dbo.Department (
    DepartmentID    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Department PRIMARY KEY,
    DepartmentCode  NVARCHAR(50)      NOT NULL CONSTRAINT UQ_Department_DepartmentCode UNIQUE,
    DepartmentName  NVARCHAR(150)     NOT NULL,
    IsActive        BIT               NOT NULL CONSTRAINT DF_Department_IsActive DEFAULT (1),
    CreatedDate     DATETIME2(3)      NOT NULL CONSTRAINT DF_Department_CreatedDate DEFAULT (SYSUTCDATETIME())
);
GO

-- 5. Unit (belongs to Company)
IF OBJECT_ID(N'dbo.Unit', N'U') IS NULL
CREATE TABLE dbo.Unit (
    UnitID       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Unit PRIMARY KEY,
    CompanyID    INT               NOT NULL CONSTRAINT FK_Unit_Company REFERENCES dbo.Company(CompanyID),
    UnitCode     NVARCHAR(50)      NOT NULL,
    UnitName     NVARCHAR(200)     NOT NULL,
    IsActive     BIT               NOT NULL CONSTRAINT DF_Unit_IsActive DEFAULT (1),
    CreatedDate  DATETIME2(3)      NOT NULL CONSTRAINT DF_Unit_CreatedDate DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT UQ_Unit_Company_UnitCode UNIQUE (CompanyID, UnitCode),
    CONSTRAINT UQ_Unit_Company_UnitID   UNIQUE (CompanyID, UnitID)
);
GO

-- 6. Process (belongs to SAPModule)
IF OBJECT_ID(N'dbo.Process', N'U') IS NULL
CREATE TABLE dbo.Process (
    ProcessID    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Process PRIMARY KEY,
    ModuleID     INT               NOT NULL CONSTRAINT FK_Process_SAPModule REFERENCES dbo.SAPModule(ModuleID),
    ProcessCode  NVARCHAR(50)      NOT NULL,
    ProcessName  NVARCHAR(200)     NOT NULL,
    IsActive     BIT               NOT NULL CONSTRAINT DF_Process_IsActive DEFAULT (1),
    CreatedDate  DATETIME2(3)      NOT NULL CONSTRAINT DF_Process_CreatedDate DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT UQ_Process_Module_ProcessCode UNIQUE (ModuleID, ProcessCode),
    CONSTRAINT UQ_Process_Module_ProcessID   UNIQUE (ModuleID, ProcessID)
);
GO

-- 7. Employee (PsNo is the sole personnel identifier)
IF OBJECT_ID(N'dbo.Employee', N'U') IS NULL
CREATE TABLE dbo.Employee (
    PsNo            NVARCHAR(50)   NOT NULL CONSTRAINT PK_Employee PRIMARY KEY,
    Name            NVARCHAR(200)  NOT NULL,
    Email           NVARCHAR(256)  NOT NULL,
    DepartmentID    INT            NOT NULL CONSTRAINT FK_Employee_Department REFERENCES dbo.Department(DepartmentID),
    Designation     NVARCHAR(150)  NULL,
    DomainUsername  NVARCHAR(200)  NULL,
    IsAdmin         BIT            NOT NULL CONSTRAINT DF_Employee_IsAdmin DEFAULT (0),
    IsActive        BIT            NOT NULL CONSTRAINT DF_Employee_IsActive DEFAULT (1),
    CreatedDate     DATETIME2(3)   NOT NULL CONSTRAINT DF_Employee_CreatedDate DEFAULT (SYSUTCDATETIME())
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Employee_DomainUsername' AND object_id = OBJECT_ID(N'dbo.Employee'))
CREATE UNIQUE NONCLUSTERED INDEX UX_Employee_DomainUsername
    ON dbo.Employee (DomainUsername)
    WHERE DomainUsername IS NOT NULL;
GO

-- 8. PowerUser (one active Power User per Process)
IF OBJECT_ID(N'dbo.PowerUser', N'U') IS NULL
CREATE TABLE dbo.PowerUser (
    PowerUserID  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PowerUser PRIMARY KEY,
    ProcessID    INT               NOT NULL CONSTRAINT FK_PowerUser_Process REFERENCES dbo.Process(ProcessID),
    PsNo         NVARCHAR(50)      NOT NULL CONSTRAINT FK_PowerUser_Employee REFERENCES dbo.Employee(PsNo),
    IsActive     BIT               NOT NULL CONSTRAINT DF_PowerUser_IsActive DEFAULT (1),
    CreatedDate  DATETIME2(3)      NOT NULL CONSTRAINT DF_PowerUser_CreatedDate DEFAULT (SYSUTCDATETIME())
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_PowerUser_ActiveProcess' AND object_id = OBJECT_ID(N'dbo.PowerUser'))
CREATE UNIQUE NONCLUSTERED INDEX UX_PowerUser_ActiveProcess
    ON dbo.PowerUser (ProcessID)
    WHERE IsActive = 1;
GO

-- 9. HODAssignment (one active HOD per Company + Unit + Department)
IF OBJECT_ID(N'dbo.HODAssignment', N'U') IS NULL
CREATE TABLE dbo.HODAssignment (
    HODAssignmentID  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_HODAssignment PRIMARY KEY,
    CompanyID        INT               NOT NULL CONSTRAINT FK_HODAssignment_Company REFERENCES dbo.Company(CompanyID),
    UnitID           INT               NOT NULL,
    DepartmentID     INT               NOT NULL CONSTRAINT FK_HODAssignment_Department REFERENCES dbo.Department(DepartmentID),
    PsNo             NVARCHAR(50)      NOT NULL CONSTRAINT FK_HODAssignment_Employee REFERENCES dbo.Employee(PsNo),
    IsActive         BIT               NOT NULL CONSTRAINT DF_HODAssignment_IsActive DEFAULT (1),
    CreatedDate      DATETIME2(3)      NOT NULL CONSTRAINT DF_HODAssignment_CreatedDate DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_HODAssignment_CompanyUnit FOREIGN KEY (CompanyID, UnitID)
        REFERENCES dbo.Unit (CompanyID, UnitID)
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_HODAssignment_ActiveOrg' AND object_id = OBJECT_ID(N'dbo.HODAssignment'))
CREATE UNIQUE NONCLUSTERED INDEX UX_HODAssignment_ActiveOrg
    ON dbo.HODAssignment (CompanyID, UnitID, DepartmentID)
    WHERE IsActive = 1;
GO

-- 10. SAPAuthorizationRequest
IF OBJECT_ID(N'dbo.SAPAuthorizationRequest', N'U') IS NULL
CREATE TABLE dbo.SAPAuthorizationRequest (
    RequestID            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SAPAuthorizationRequest PRIMARY KEY,
    RequestTypeID        INT               NOT NULL CONSTRAINT FK_SAPAuthReq_RequestType REFERENCES dbo.RequestType(RequestTypeID),
    EmployeePsNo         NVARCHAR(50)      NOT NULL CONSTRAINT FK_SAPAuthReq_Employee REFERENCES dbo.Employee(PsNo),
    DepartmentID         INT               NOT NULL CONSTRAINT FK_SAPAuthReq_Department REFERENCES dbo.Department(DepartmentID),
    CompanyID            INT               NOT NULL CONSTRAINT FK_SAPAuthReq_Company REFERENCES dbo.Company(CompanyID),
    UnitID               INT               NOT NULL,
    ModuleID             INT               NOT NULL CONSTRAINT FK_SAPAuthReq_SAPModule REFERENCES dbo.SAPModule(ModuleID),
    ProcessID            INT               NOT NULL,
    PowerUserPsNo        NVARCHAR(50)      NOT NULL CONSTRAINT FK_SAPAuthReq_PowerUserEmployee REFERENCES dbo.Employee(PsNo),
    HODPsNo              NVARCHAR(50)      NOT NULL CONSTRAINT FK_SAPAuthReq_HODEmployee REFERENCES dbo.Employee(PsNo),
    CurrentApproverPsNo  NVARCHAR(50)      NULL     CONSTRAINT FK_SAPAuthReq_CurrentApproverEmployee REFERENCES dbo.Employee(PsNo),
    Plant                NVARCHAR(500)     NULL,
    PurchasingGroup      NVARCHAR(500)     NULL,
    ProfitCenter         NVARCHAR(500)     NULL,
    CostCenter           NVARCHAR(500)     NULL,
    Currency             NVARCHAR(500)     NULL,
    Remarks              NVARCHAR(500)     NULL,
    RequestStatus        NVARCHAR(40)      NOT NULL,
    IdempotencyKey       NVARCHAR(100)     NULL,
    CreatedDate          DATETIME2(3)      NOT NULL CONSTRAINT DF_SAPAuthReq_CreatedDate DEFAULT (SYSUTCDATETIME()),
    UpdatedDate          DATETIME2(3)      NOT NULL CONSTRAINT DF_SAPAuthReq_UpdatedDate DEFAULT (SYSUTCDATETIME()),
    CompletedDate        DATETIME2(3)      NULL,
    CONSTRAINT FK_SAPAuthReq_CompanyUnit FOREIGN KEY (CompanyID, UnitID)
        REFERENCES dbo.Unit (CompanyID, UnitID),
    CONSTRAINT FK_SAPAuthReq_ModuleProcess FOREIGN KEY (ModuleID, ProcessID)
        REFERENCES dbo.Process (ModuleID, ProcessID),
    CONSTRAINT CK_SAPAuthReq_RequestStatus CHECK (
        RequestStatus IN (
            N'PendingPowerUser',
            N'PendingHOD',
            N'Approved',
            N'RejectedByPowerUser',
            N'RejectedByHOD'
        )
    ),
    CONSTRAINT CK_SAPAuthReq_RemarksLen CHECK (Remarks IS NULL OR LEN(Remarks) <= 500)
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_SAPAuthReq_IdempotencyKey' AND object_id = OBJECT_ID(N'dbo.SAPAuthorizationRequest'))
CREATE UNIQUE NONCLUSTERED INDEX UX_SAPAuthReq_IdempotencyKey
    ON dbo.SAPAuthorizationRequest (IdempotencyKey)
    WHERE IdempotencyKey IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SAPAuthReq_EmployeePsNo' AND object_id = OBJECT_ID(N'dbo.SAPAuthorizationRequest'))
CREATE NONCLUSTERED INDEX IX_SAPAuthReq_EmployeePsNo
    ON dbo.SAPAuthorizationRequest (EmployeePsNo, CreatedDate DESC);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SAPAuthReq_Approvers' AND object_id = OBJECT_ID(N'dbo.SAPAuthorizationRequest'))
CREATE NONCLUSTERED INDEX IX_SAPAuthReq_Approvers
    ON dbo.SAPAuthorizationRequest (RequestStatus, CurrentApproverPsNo)
    INCLUDE (PowerUserPsNo, HODPsNo, CreatedDate);
GO

-- 11. RequestApproval (one record per RequestID + ApproverRole)
IF OBJECT_ID(N'dbo.RequestApproval', N'U') IS NULL
CREATE TABLE dbo.RequestApproval (
    ApprovalID      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RequestApproval PRIMARY KEY,
    RequestID       INT               NOT NULL CONSTRAINT FK_RequestApproval_Request REFERENCES dbo.SAPAuthorizationRequest(RequestID),
    ApproverRole    NVARCHAR(20)      NOT NULL,
    ApproverPsNo    NVARCHAR(50)      NOT NULL CONSTRAINT FK_RequestApproval_Employee REFERENCES dbo.Employee(PsNo),
    ApprovalStatus  NVARCHAR(20)      NOT NULL,
    Comments        NVARCHAR(500)     NULL,
    CreatedDate     DATETIME2(3)      NOT NULL CONSTRAINT DF_RequestApproval_CreatedDate DEFAULT (SYSUTCDATETIME()),
    ActionDate      DATETIME2(3)      NULL,
    CONSTRAINT UQ_RequestApproval_Request_Role UNIQUE (RequestID, ApproverRole),
    CONSTRAINT CK_RequestApproval_Role CHECK (ApproverRole IN (N'PowerUser', N'HOD')),
    CONSTRAINT CK_RequestApproval_Status CHECK (ApprovalStatus IN (N'Pending', N'Approved', N'Rejected')),
    CONSTRAINT CK_RequestApproval_CommentsLen CHECK (Comments IS NULL OR LEN(Comments) <= 500)
);
GO

-- 12. RequestAttachment (metadata only; binary files stored outside wwwroot)
IF OBJECT_ID(N'dbo.RequestAttachment', N'U') IS NULL
CREATE TABLE dbo.RequestAttachment (
    AttachmentID      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RequestAttachment PRIMARY KEY,
    RequestID         INT               NOT NULL CONSTRAINT FK_RequestAttachment_Request REFERENCES dbo.SAPAuthorizationRequest(RequestID),
    OriginalFileName  NVARCHAR(260)     NOT NULL,
    StoredFileName    NVARCHAR(260)     NOT NULL CONSTRAINT UQ_RequestAttachment_StoredFileName UNIQUE,
    ContentType       NVARCHAR(150)     NOT NULL,
    FileExtension     NVARCHAR(20)      NOT NULL,
    FileSizeBytes     BIGINT            NOT NULL,
    StoragePath       NVARCHAR(500)     NOT NULL,
    UploadedByPsNo    NVARCHAR(50)      NOT NULL CONSTRAINT FK_RequestAttachment_Employee REFERENCES dbo.Employee(PsNo),
    UploadedDate      DATETIME2(3)      NOT NULL CONSTRAINT DF_RequestAttachment_UploadedDate DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT CK_RequestAttachment_FileSize CHECK (FileSizeBytes BETWEEN 1 AND 5242880)
);
GO

-- ============================================================================
-- Reference RequestType seed (matches business specification; idempotent).
-- Note: Company, Unit, Department, SAPModule, Process, Employee, PowerUser,
-- and HODAssignment master records MUST be loaded from approved L&T master
-- data (not fabricated here).
-- ============================================================================
IF NOT EXISTS (SELECT 1 FROM dbo.RequestType WHERE RequestTypeCode = N'NEW')
    INSERT INTO dbo.RequestType (RequestTypeCode, RequestTypeName, IsActive)
    VALUES (N'NEW', N'New SAP Authorization', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.RequestType WHERE RequestTypeCode = N'MODIFY')
    INSERT INTO dbo.RequestType (RequestTypeCode, RequestTypeName, IsActive)
    VALUES (N'MODIFY', N'Modification of Existing Authorization', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.RequestType WHERE RequestTypeCode = N'REMOVE')
    INSERT INTO dbo.RequestType (RequestTypeCode, RequestTypeName, IsActive)
    VALUES (N'REMOVE', N'Removal of Existing Authorization', 1);
GO
