-- ============================================================================
-- LOCAL DEVELOPMENT / TEST SAMPLE DATA ONLY
-- Do NOT run this script against a production database.
-- Maps current Windows developer account (LAPTOP-QJ29E5HA\prian) to an
-- active Employee (Admin) record so all Razor Pages, dropdowns, auto-assigned
-- approver cards, approvals, reports, and Master Data can be tested locally.
-- ============================================================================

USE [SAPAuthorizationDB];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Departments
IF NOT EXISTS (SELECT 1 FROM dbo.Department WHERE DepartmentCode = N'IT')
    INSERT INTO dbo.Department (DepartmentCode, DepartmentName, IsActive) VALUES (N'IT', N'Information Technology', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.Department WHERE DepartmentCode = N'FIN')
    INSERT INTO dbo.Department (DepartmentCode, DepartmentName, IsActive) VALUES (N'FIN', N'Finance & Accounts', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.Department WHERE DepartmentCode = N'PROC')
    INSERT INTO dbo.Department (DepartmentCode, DepartmentName, IsActive) VALUES (N'PROC', N'Procurement', 1);
GO

-- Companies
IF NOT EXISTS (SELECT 1 FROM dbo.Company WHERE CompanyCode = N'LTECL')
    INSERT INTO dbo.Company (CompanyCode, CompanyName, IsActive) VALUES (N'LTECL', N'L&T Energy - CarbonLite Solutions', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.Company WHERE CompanyCode = N'LTINF')
    INSERT INTO dbo.Company (CompanyCode, CompanyName, IsActive) VALUES (N'LTINF', N'L&T Power Infrastructure', 1);
GO

-- Units
DECLARE @Comp1 INT = (SELECT CompanyID FROM dbo.Company WHERE CompanyCode = N'LTECL');
DECLARE @Comp2 INT = (SELECT CompanyID FROM dbo.Company WHERE CompanyCode = N'LTINF');

IF NOT EXISTS (SELECT 1 FROM dbo.Unit WHERE CompanyID = @Comp1 AND UnitCode = N'HAZ')
    INSERT INTO dbo.Unit (CompanyID, UnitCode, UnitName, IsActive) VALUES (@Comp1, N'HAZ', N'Hazira Manufacturing Complex', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.Unit WHERE CompanyID = @Comp1 AND UnitCode = N'VAD')
    INSERT INTO dbo.Unit (CompanyID, UnitCode, UnitName, IsActive) VALUES (@Comp1, N'VAD', N'Vadodara Engineering Center', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.Unit WHERE CompanyID = @Comp2 AND UnitCode = N'POW')
    INSERT INTO dbo.Unit (CompanyID, UnitCode, UnitName, IsActive) VALUES (@Comp2, N'POW', N'Powai Corporate Campus', 1);
GO

-- SAP Modules
IF NOT EXISTS (SELECT 1 FROM dbo.SAPModule WHERE ModuleCode = N'MM')
    INSERT INTO dbo.SAPModule (ModuleCode, ModuleName, IsActive) VALUES (N'MM', N'Materials Management', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.SAPModule WHERE ModuleCode = N'FI')
    INSERT INTO dbo.SAPModule (ModuleCode, ModuleName, IsActive) VALUES (N'FI', N'Financial Accounting', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.SAPModule WHERE ModuleCode = N'PP')
    INSERT INTO dbo.SAPModule (ModuleCode, ModuleName, IsActive) VALUES (N'PP', N'Production Planning', 1);
GO

-- Processes
DECLARE @ModMM INT = (SELECT ModuleID FROM dbo.SAPModule WHERE ModuleCode = N'MM');
DECLARE @ModFI INT = (SELECT ModuleID FROM dbo.SAPModule WHERE ModuleCode = N'FI');
DECLARE @ModPP INT = (SELECT ModuleID FROM dbo.SAPModule WHERE ModuleCode = N'PP');

IF NOT EXISTS (SELECT 1 FROM dbo.Process WHERE ModuleID = @ModMM AND ProcessCode = N'PO')
    INSERT INTO dbo.Process (ModuleID, ProcessCode, ProcessName, IsActive) VALUES (@ModMM, N'PO', N'Purchase Order Management', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.Process WHERE ModuleID = @ModMM AND ProcessCode = N'INV')
    INSERT INTO dbo.Process (ModuleID, ProcessCode, ProcessName, IsActive) VALUES (@ModMM, N'INV', N'Inventory & Goods Receipt', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.Process WHERE ModuleID = @ModFI AND ProcessCode = N'AP')
    INSERT INTO dbo.Process (ModuleID, ProcessCode, ProcessName, IsActive) VALUES (@ModFI, N'AP', N'Accounts Payable', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.Process WHERE ModuleID = @ModFI AND ProcessCode = N'GL')
    INSERT INTO dbo.Process (ModuleID, ProcessCode, ProcessName, IsActive) VALUES (@ModFI, N'GL', N'General Ledger', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.Process WHERE ModuleID = @ModPP AND ProcessCode = N'WO')
    INSERT INTO dbo.Process (ModuleID, ProcessCode, ProcessName, IsActive) VALUES (@ModPP, N'WO', N'Work Order Execution', 1);
GO

-- Sample Employees (including current local Windows login mapped as Admin)
DECLARE @DeptIT INT = (SELECT DepartmentID FROM dbo.Department WHERE DepartmentCode = N'IT');

IF NOT EXISTS (SELECT 1 FROM dbo.Employee WHERE PsNo = N'20033616')
    INSERT INTO dbo.Employee (PsNo, Name, Email, DepartmentID, Designation, DomainUsername, IsAdmin, IsActive)
    VALUES (N'20033616', N'Local Developer', N'dev.local@example.com', @DeptIT, N'Engineer', N'LAPTOP-QJ29E5HA\prian', 1, 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Employee WHERE PsNo = N'20010001')
    INSERT INTO dbo.Employee (PsNo, Name, Email, DepartmentID, Designation, DomainUsername, IsAdmin, IsActive)
    VALUES (N'20010001', N'Sample Power User', N'poweruser.local@example.com', @DeptIT, N'SAP Power User', NULL, 0, 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Employee WHERE PsNo = N'20020001')
    INSERT INTO dbo.Employee (PsNo, Name, Email, DepartmentID, Designation, DomainUsername, IsAdmin, IsActive)
    VALUES (N'20020001', N'Sample HOD', N'hod.local@example.com', @DeptIT, N'Head of Department', NULL, 0, 1);
GO

-- Power User Assignments (1 active per Process)
DECLARE @ProcPO INT  = (SELECT ProcessID FROM dbo.Process WHERE ProcessCode = N'PO');
DECLARE @ProcINV INT = (SELECT ProcessID FROM dbo.Process WHERE ProcessCode = N'INV');
DECLARE @ProcAP INT  = (SELECT ProcessID FROM dbo.Process WHERE ProcessCode = N'AP');
DECLARE @ProcGL INT  = (SELECT ProcessID FROM dbo.Process WHERE ProcessCode = N'GL');
DECLARE @ProcWO INT  = (SELECT ProcessID FROM dbo.Process WHERE ProcessCode = N'WO');

IF NOT EXISTS (SELECT 1 FROM dbo.PowerUser WHERE ProcessID = @ProcPO AND IsActive = 1)
    INSERT INTO dbo.PowerUser (ProcessID, PsNo, IsActive) VALUES (@ProcPO, N'20010001', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.PowerUser WHERE ProcessID = @ProcINV AND IsActive = 1)
    INSERT INTO dbo.PowerUser (ProcessID, PsNo, IsActive) VALUES (@ProcINV, N'20010001', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.PowerUser WHERE ProcessID = @ProcAP AND IsActive = 1)
    INSERT INTO dbo.PowerUser (ProcessID, PsNo, IsActive) VALUES (@ProcAP, N'20010001', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.PowerUser WHERE ProcessID = @ProcGL AND IsActive = 1)
    INSERT INTO dbo.PowerUser (ProcessID, PsNo, IsActive) VALUES (@ProcGL, N'20010001', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.PowerUser WHERE ProcessID = @ProcWO AND IsActive = 1)
    INSERT INTO dbo.PowerUser (ProcessID, PsNo, IsActive) VALUES (@ProcWO, N'20010001', 1);
GO

-- HOD Assignments (1 active per Company + Unit + Department)
DECLARE @DeptIT2 INT = (SELECT DepartmentID FROM dbo.Department WHERE DepartmentCode = N'IT');
DECLARE @C1 INT = (SELECT CompanyID FROM dbo.Company WHERE CompanyCode = N'LTECL');
DECLARE @C2 INT = (SELECT CompanyID FROM dbo.Company WHERE CompanyCode = N'LTINF');
DECLARE @U1 INT = (SELECT UnitID FROM dbo.Unit WHERE CompanyID = @C1 AND UnitCode = N'HAZ');
DECLARE @U2 INT = (SELECT UnitID FROM dbo.Unit WHERE CompanyID = @C1 AND UnitCode = N'VAD');
DECLARE @U3 INT = (SELECT UnitID FROM dbo.Unit WHERE CompanyID = @C2 AND UnitCode = N'POW');

IF NOT EXISTS (SELECT 1 FROM dbo.HODAssignment WHERE CompanyID = @C1 AND UnitID = @U1 AND DepartmentID = @DeptIT2 AND IsActive = 1)
    INSERT INTO dbo.HODAssignment (CompanyID, UnitID, DepartmentID, PsNo, IsActive) VALUES (@C1, @U1, @DeptIT2, N'20020001', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.HODAssignment WHERE CompanyID = @C1 AND UnitID = @U2 AND DepartmentID = @DeptIT2 AND IsActive = 1)
    INSERT INTO dbo.HODAssignment (CompanyID, UnitID, DepartmentID, PsNo, IsActive) VALUES (@C1, @U2, @DeptIT2, N'20020001', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.HODAssignment WHERE CompanyID = @C2 AND UnitID = @U3 AND DepartmentID = @DeptIT2 AND IsActive = 1)
    INSERT INTO dbo.HODAssignment (CompanyID, UnitID, DepartmentID, PsNo, IsActive) VALUES (@C2, @U3, @DeptIT2, N'20020001', 1);
GO
