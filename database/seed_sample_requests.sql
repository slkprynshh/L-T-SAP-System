-- Idempotent seed script: realistic SAPAuthorizationRequest + RequestApproval rows
-- across all 10 dummy Employees (20030001-20030010), routed to their dedicated
-- Power Users (20010001-20010006) and HODs (20020001-20020004).
-- Safe to re-run: checks IdempotencyKey before inserting.

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

SET NOCOUNT ON;

DECLARE @Seed TABLE (
    IdempotencyKey      NVARCHAR(100) NOT NULL PRIMARY KEY,
    RequestTypeID       INT           NOT NULL,
    EmployeePsNo        NVARCHAR(50)  NOT NULL,
    DepartmentID        INT           NOT NULL,
    CompanyID           INT           NOT NULL,
    ModuleID            INT           NOT NULL,
    ProcessID           INT           NOT NULL,
    PowerUserPsNo       NVARCHAR(50)  NOT NULL,
    HODPsNo             NVARCHAR(50)  NOT NULL,
    CurrentApproverPsNo NVARCHAR(50)  NULL,
    Plant               NVARCHAR(250) NULL,
    PurchasingGroup     NVARCHAR(250) NULL,
    ProfitCenter        NVARCHAR(250) NULL,
    CostCenter          NVARCHAR(250) NULL,
    Currency            NVARCHAR(10)  NULL,
    Remarks             NVARCHAR(500) NULL,
    RequestStatus       NVARCHAR(50)  NOT NULL,
    PuComments          NVARCHAR(500) NULL,
    HodComments         NVARCHAR(500) NULL,
    DaysAgo             INT           NOT NULL
);

INSERT INTO @Seed VALUES
-- === Power User 20010001 -> HOD 20020001 (Employees 20030001, 20030002) ===
('SEED-REQ-20030001-01', 1, '20030001', 1, 1, 1, 1, '20010001', '20020001', '20010001',
 '0100 - Hazira Plant', '001 - EPC Procurement', '0000101000', '0000201100', 'INR',
 'Need SAP MM Purchase Order creation access for Q1 EPC project procurement.', 'PendingPowerUser', NULL, NULL, 1),
('SEED-REQ-20030002-01', 2, '20030002', 1, 1, 1, 2, '20010001', '20020001', '20020001',
 '0200 - Powai Campus', '002 - Materials', '0000102000', '0000201200', 'INR',
 'Modify Goods Receipt authorization to include return delivery movement types.', 'PendingHOD',
 'Verified against plant role matrix. Approved for HOD final sign-off.', NULL, 3),

-- === Power User 20010002 -> HOD 20020001 (Employee 20030003) ===
('SEED-REQ-20030003-01', 1, '20030003', 1, 2, 2, 3, '20010002', '20020001', '20010002',
 '0300 - Vadodara Hub', '003 - Finance Ops', '0000103000', '0000202100', 'INR',
 'Requesting Accounts Payable invoice posting access for vendor reconciliation.', 'PendingPowerUser', NULL, NULL, 1),
('SEED-REQ-20030003-02', 2, '20030003', 1, 2, 2, 4, '20010002', '20020001', '20020001',
 '0300 - Vadodara Hub', '003 - Finance Ops', '0000103000', '0000202200', 'USD',
 'Extend General Ledger display role to cover USD consolidation reports.', 'PendingHOD',
 'Business justification confirmed with Finance lead.', NULL, 2),
('SEED-REQ-20030003-03', 3, '20030003', 1, 1, 1, 1, '20010002', '20020001', NULL,
 '0100 - Hazira Plant', '001 - EPC Procurement', '0000101000', '0000201100', 'INR',
 'Remove obsolete PO release authorization after internal role rotation.', 'Approved',
 'Confirmed role is no longer required for current assignment.', 'Final approval granted. Remove access in SAP.', 6),

-- === Power User 20010003 -> HOD 20020002 (Employees 20030004, 20030005) ===
('SEED-REQ-20030004-01', 1, '20030004', 1, 1, 3, 5, '20010003', '20020002', '20010003',
 '0400 - Chennai Works', '004 - Production', '0000104000', '0000203100', 'INR',
 'New Work Order Execution authorization for line scheduling team.', 'PendingPowerUser', NULL, NULL, 1),
('SEED-REQ-20030004-02', 2, '20030004', 1, 2, 1, 1, '20010003', '20020002', '20020002',
 '0400 - Chennai Works', '004 - Production', '0000104000', '0000203200', 'INR',
 'Increase PO approval view limit for tracking turbine component orders.', 'PendingHOD',
 'Reviewed by Power User 3. Access scope matches project requirement.', NULL, 3),
('SEED-REQ-20030005-01', 1, '20030005', 1, 1, 1, 2, '20010003', '20020002', NULL,
 '0500 - Coimbatore Unit', '005 - Inventory', '0000105000', '0000203300', 'INR',
 'Requesting Inventory & Goods Receipt posting for incoming raw materials.', 'Approved',
 'Role verified against storekeeper SOP.', 'Approved for production use.', 7),

-- === Power User 20010004 -> HOD 20020002 (Employee 20030006) ===
('SEED-REQ-20030006-01', 1, '20030006', 1, 2, 2, 3, '20010004', '20020002', '20010004',
 '0600 - Pune Office', '006 - AP Desk', '0000106000', '0000204100', 'EUR',
 'Need EUR vendor invoice verification access for European suppliers.', 'PendingPowerUser', NULL, NULL, 2),
('SEED-REQ-20030006-02', 2, '20030006', 1, 2, 2, 4, '20010004', '20020002', NULL,
 '0600 - Pune Office', '006 - GL Team', '0000106000', '0000204200', 'INR',
 'Requesting manual journal entry posting access in General Ledger.', 'RejectedByPowerUser',
 'Rejected: SoD conflict with existing AP vendor master creation role.', NULL, 4),
('SEED-REQ-20030006-03', 1, '20030006', 1, 1, 3, 5, '20010004', '20020002', '20020002',
 '0600 - Pune Office', '006 - Operations', '0000106000', '0000204300', 'INR',
 'Work Order Execution display access for project cost tracking.', 'PendingHOD',
 'Display-only access verified. No SoD conflicts found.', NULL, 2),

-- === Power User 20010005 -> HOD 20020003 (Employees 20030007, 20030008) ===
('SEED-REQ-20030007-01', 1, '20030007', 1, 1, 1, 1, '20010005', '20020003', '20010005',
 '0700 - Kattupalli Yard', '007 - EPC Buy', '0000107000', '0000205100', 'INR',
 'Purchase Order Management access for offshore fabrication packages.', 'PendingPowerUser', NULL, NULL, 1),
('SEED-REQ-20030007-02', 2, '20030007', 1, 2, 1, 2, '20010005', '20020003', '20020003',
 '0700 - Kattupalli Yard', '007 - Yard Stores', '0000107000', '0000205200', 'INR',
 'Add goods receipt reversal permission for damaged consignment handling.', 'PendingHOD',
 'Verified with Yard Logistics Manager. Forwarding to HOD 3.', NULL, 3),
('SEED-REQ-20030008-01', 1, '20030008', 1, 1, 2, 3, '20010005', '20020003', NULL,
 '0700 - Kattupalli Yard', '007 - Finance', '0000107000', '0000205300', 'INR',
 'Accounts Payable payment run monitoring access.', 'RejectedByHOD',
 'Power User check passed for read-only payment monitoring.',
 'Rejected by HOD 3: Use consolidated MIS report instead of direct SAP role.', 5),
('SEED-REQ-20030008-02', 1, '20030008', 1, 1, 3, 5, '20010005', '20020003', NULL,
 '0700 - Kattupalli Yard', '007 - Planning', '0000107000', '0000205400', 'INR',
 'Work Order Execution confirmation access for assembly bay.', 'Approved',
 'Checked against active planning matrix.', 'Approved. Please proceed with provisioning.', 8),

-- === Power User 20010006 -> HOD 20020004 (Employees 20030009, 20030010) ===
('SEED-REQ-20030009-01', 1, '20030009', 1, 2, 1, 1, '20010006', '20020004', '20010006',
 '0800 - Surat Works', '008 - Procurement', '0000108000', '0000206100', 'INR',
 'New SAP ID request for Purchase Order Management at Surat facility.', 'PendingPowerUser', NULL, NULL, 1),
('SEED-REQ-20030009-02', 2, '20030009', 1, 1, 2, 4, '20010006', '20020004', '20020004',
 '0800 - Surat Works', '008 - Accounts', '0000108000', '0000206200', 'INR',
 'General Ledger trial balance export access for monthly close.', 'PendingHOD',
 'Approved by Power User 6. Matches monthly close responsibilities.', NULL, 2),
('SEED-REQ-20030010-01', 1, '20030010', 1, 2, 1, 2, '20010006', '20020004', NULL,
 '0900 - Nagpur Unit', '009 - Warehouse', '0000109000', '0000206300', 'INR',
 'Inventory & Goods Receipt role for newly commissioned warehouse.', 'Approved',
 'Verified warehouse training completion.', 'Final approval granted by HOD 4.', 6);

-- Insert requests that do not already exist
INSERT INTO dbo.SAPAuthorizationRequest (
    RequestTypeID, EmployeePsNo, DepartmentID, CompanyID, ModuleID, ProcessID,
    PowerUserPsNo, HODPsNo, CurrentApproverPsNo,
    Plant, PurchasingGroup, ProfitCenter, CostCenter, Currency, Remarks,
    RequestStatus, IdempotencyKey, CreatedDate, UpdatedDate, CompletedDate
)
SELECT
    s.RequestTypeID, s.EmployeePsNo, s.DepartmentID, s.CompanyID, s.ModuleID, s.ProcessID,
    s.PowerUserPsNo, s.HODPsNo, s.CurrentApproverPsNo,
    s.Plant, s.PurchasingGroup, s.ProfitCenter, s.CostCenter, s.Currency, s.Remarks,
    s.RequestStatus, s.IdempotencyKey,
    DATEADD(DAY, -s.DaysAgo, SYSUTCDATETIME()),
    DATEADD(DAY, -s.DaysAgo + 1, SYSUTCDATETIME()),
    CASE WHEN s.RequestStatus IN ('Approved', 'RejectedByPowerUser', 'RejectedByHOD')
         THEN DATEADD(DAY, -s.DaysAgo + 1, SYSUTCDATETIME())
         ELSE NULL END
FROM @Seed s
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.SAPAuthorizationRequest r
    WHERE r.IdempotencyKey = s.IdempotencyKey
);

-- Insert PowerUser approval rows (missing ones only)
INSERT INTO dbo.RequestApproval (
    RequestID, ApproverRole, ApproverPsNo, ApprovalStatus, Comments, CreatedDate, ActionDate
)
SELECT
    r.RequestID,
    'PowerUser',
    s.PowerUserPsNo,
    CASE
        WHEN s.RequestStatus = 'PendingPowerUser'    THEN 'Pending'
        WHEN s.RequestStatus = 'RejectedByPowerUser' THEN 'Rejected'
        ELSE 'Approved'
    END,
    s.PuComments,
    r.CreatedDate,
    CASE WHEN s.RequestStatus = 'PendingPowerUser' THEN NULL ELSE DATEADD(HOUR, 6, r.CreatedDate) END
FROM @Seed s
INNER JOIN dbo.SAPAuthorizationRequest r ON r.IdempotencyKey = s.IdempotencyKey
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.RequestApproval a
    WHERE a.RequestID = r.RequestID AND a.ApproverRole = 'PowerUser'
);

-- Insert HOD approval rows for requests that reached HOD stage
INSERT INTO dbo.RequestApproval (
    RequestID, ApproverRole, ApproverPsNo, ApprovalStatus, Comments, CreatedDate, ActionDate
)
SELECT
    r.RequestID,
    'HOD',
    s.HODPsNo,
    CASE
        WHEN s.RequestStatus = 'PendingHOD'    THEN 'Pending'
        WHEN s.RequestStatus = 'RejectedByHOD' THEN 'Rejected'
        ELSE 'Approved'
    END,
    s.HodComments,
    DATEADD(HOUR, 6, r.CreatedDate),
    CASE WHEN s.RequestStatus = 'PendingHOD' THEN NULL ELSE DATEADD(HOUR, 18, r.CreatedDate) END
FROM @Seed s
INNER JOIN dbo.SAPAuthorizationRequest r ON r.IdempotencyKey = s.IdempotencyKey
WHERE s.RequestStatus IN ('PendingHOD', 'Approved', 'RejectedByHOD')
  AND NOT EXISTS (
    SELECT 1 FROM dbo.RequestApproval a
    WHERE a.RequestID = r.RequestID AND a.ApproverRole = 'HOD'
);

PRINT 'Sample requests seeded successfully.';
GO
