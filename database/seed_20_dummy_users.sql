-- ============================================================================
-- Shakti - Idempotent Seed for 20 Dummy Users & Deterministic Routing Hierarchy
--   * 4 HODs (20020001-20020004)
--   * 6 Power Users (20010001-20010006)
--   * 10 Employees (20030001-20030010)
-- Preserves existing 20033616 (Local Developer / Admin) untouched.
-- ============================================================================
USE [SAPAuthorizationDB];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH(N'dbo.Employee', N'AssignedPowerUserPsNo') IS NULL
    ALTER TABLE dbo.Employee ADD AssignedPowerUserPsNo NVARCHAR(50) NULL;
IF COL_LENGTH(N'dbo.Employee', N'AssignedHodPsNo') IS NULL
    ALTER TABLE dbo.Employee ADD AssignedHodPsNo NVARCHAR(50) NULL;
GO

DECLARE @DeptIT INT = (SELECT TOP 1 DepartmentID FROM dbo.Department WHERE DepartmentCode = N'IT');
IF @DeptIT IS NULL SET @DeptIT = (SELECT TOP 1 DepartmentID FROM dbo.Department);

-- 1. Upsert 4 HODs
MERGE dbo.Employee AS target
USING (VALUES
    (N'20020001', N'Dummy HOD 1', N'hod1.dummy@example.com', @DeptIT, N'Head of Department', NULL, NULL),
    (N'20020002', N'Dummy HOD 2', N'hod2.dummy@example.com', @DeptIT, N'Head of Department', NULL, NULL),
    (N'20020003', N'Dummy HOD 3', N'hod3.dummy@example.com', @DeptIT, N'Head of Department', NULL, NULL),
    (N'20020004', N'Dummy HOD 4', N'hod4.dummy@example.com', @DeptIT, N'Head of Department', NULL, NULL)
) AS src (PsNo, Name, Email, DepartmentID, Designation, AssignedPowerUserPsNo, AssignedHodPsNo)
ON target.PsNo = src.PsNo
WHEN MATCHED THEN
    UPDATE SET Name = src.Name, Email = src.Email, Designation = src.Designation, IsActive = 1,
               AssignedPowerUserPsNo = src.AssignedPowerUserPsNo, AssignedHodPsNo = src.AssignedHodPsNo
WHEN NOT MATCHED THEN
    INSERT (PsNo, Name, Email, DepartmentID, Designation, DomainUsername, IsAdmin, IsActive, AssignedPowerUserPsNo, AssignedHodPsNo)
    VALUES (src.PsNo, src.Name, src.Email, src.DepartmentID, src.Designation, NULL, 0, 1, src.AssignedPowerUserPsNo, src.AssignedHodPsNo);

-- 2. Upsert 6 Power Users (-> Dedicated HOD)
MERGE dbo.Employee AS target
USING (VALUES
    (N'20010001', N'Dummy Power User 1', N'pu1.dummy@example.com', @DeptIT, N'SAP Power User', NULL, N'20020001'),
    (N'20010002', N'Dummy Power User 2', N'pu2.dummy@example.com', @DeptIT, N'SAP Power User', NULL, N'20020001'),
    (N'20010003', N'Dummy Power User 3', N'pu3.dummy@example.com', @DeptIT, N'SAP Power User', NULL, N'20020002'),
    (N'20010004', N'Dummy Power User 4', N'pu4.dummy@example.com', @DeptIT, N'SAP Power User', NULL, N'20020002'),
    (N'20010005', N'Dummy Power User 5', N'pu5.dummy@example.com', @DeptIT, N'SAP Power User', NULL, N'20020003'),
    (N'20010006', N'Dummy Power User 6', N'pu6.dummy@example.com', @DeptIT, N'SAP Power User', NULL, N'20020004')
) AS src (PsNo, Name, Email, DepartmentID, Designation, AssignedPowerUserPsNo, AssignedHodPsNo)
ON target.PsNo = src.PsNo
WHEN MATCHED THEN
    UPDATE SET Name = src.Name, Email = src.Email, Designation = src.Designation, IsActive = 1,
               AssignedPowerUserPsNo = src.AssignedPowerUserPsNo, AssignedHodPsNo = src.AssignedHodPsNo
WHEN NOT MATCHED THEN
    INSERT (PsNo, Name, Email, DepartmentID, Designation, DomainUsername, IsAdmin, IsActive, AssignedPowerUserPsNo, AssignedHodPsNo)
    VALUES (src.PsNo, src.Name, src.Email, src.DepartmentID, src.Designation, NULL, 0, 1, src.AssignedPowerUserPsNo, src.AssignedHodPsNo);

-- 3. Upsert 10 Employees (-> Dedicated Power User + Dedicated HOD)
MERGE dbo.Employee AS target
USING (VALUES
    (N'20030001', N'Dummy Employee 1',  N'emp1.dummy@example.com',  @DeptIT, N'Employee', N'20010001', N'20020001'),
    (N'20030002', N'Dummy Employee 2',  N'emp2.dummy@example.com',  @DeptIT, N'Employee', N'20010001', N'20020001'),
    (N'20030003', N'Dummy Employee 3',  N'emp3.dummy@example.com',  @DeptIT, N'Employee', N'20010002', N'20020001'),
    (N'20030004', N'Dummy Employee 4',  N'emp4.dummy@example.com',  @DeptIT, N'Employee', N'20010003', N'20020002'),
    (N'20030005', N'Dummy Employee 5',  N'emp5.dummy@example.com',  @DeptIT, N'Employee', N'20010003', N'20020002'),
    (N'20030006', N'Dummy Employee 6',  N'emp6.dummy@example.com',  @DeptIT, N'Employee', N'20010004', N'20020002'),
    (N'20030007', N'Dummy Employee 7',  N'emp7.dummy@example.com',  @DeptIT, N'Employee', N'20010005', N'20020003'),
    (N'20030008', N'Dummy Employee 8',  N'emp8.dummy@example.com',  @DeptIT, N'Employee', N'20010005', N'20020003'),
    (N'20030009', N'Dummy Employee 9',  N'emp9.dummy@example.com',  @DeptIT, N'Employee', N'20010006', N'20020004'),
    (N'20030010', N'Dummy Employee 10', N'emp10.dummy@example.com', @DeptIT, N'Employee', N'20010006', N'20020004')
) AS src (PsNo, Name, Email, DepartmentID, Designation, AssignedPowerUserPsNo, AssignedHodPsNo)
ON target.PsNo = src.PsNo
WHEN MATCHED THEN
    UPDATE SET Name = src.Name, Email = src.Email, Designation = src.Designation, IsActive = 1,
               AssignedPowerUserPsNo = src.AssignedPowerUserPsNo, AssignedHodPsNo = src.AssignedHodPsNo
WHEN NOT MATCHED THEN
    INSERT (PsNo, Name, Email, DepartmentID, Designation, DomainUsername, IsAdmin, IsActive, AssignedPowerUserPsNo, AssignedHodPsNo)
    VALUES (src.PsNo, src.Name, src.Email, src.DepartmentID, src.Designation, NULL, 0, 1, src.AssignedPowerUserPsNo, src.AssignedHodPsNo);
GO
