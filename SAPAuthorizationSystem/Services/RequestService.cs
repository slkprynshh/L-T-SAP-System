using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SAPAuthorizationSystem.Constants;
using SAPAuthorizationSystem.Data;
using SAPAuthorizationSystem.Models;
using SAPAuthorizationSystem.Services.Interfaces;
using SAPAuthorizationSystem.ViewModels;

namespace SAPAuthorizationSystem.Services;

public class RequestService : IRequestService
{
    private readonly ApplicationDbContext _context;
    private readonly IMasterDataService _masterDataService;
    private readonly IAttachmentService _attachmentService;
    private readonly IEmailService _emailService;
    private readonly ILogger<RequestService> _logger;

    public RequestService(
        ApplicationDbContext context,
        IMasterDataService masterDataService,
        IAttachmentService attachmentService,
        IEmailService emailService,
        ILogger<RequestService> logger)
    {
        _context = context;
        _masterDataService = masterDataService;
        _attachmentService = attachmentService;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<ServiceResult<int>> SubmitRequestAsync(
        SAPAuthorizationRequestInputModel input,
        EmployeeProfileViewModel employee,
        CancellationToken cancellationToken = default)
    {
        // Idempotency check to prevent duplicate submissions
        var idempotencyKey = string.IsNullOrWhiteSpace(input.IdempotencyKey)
            ? null
            : input.IdempotencyKey.Trim();

        if (idempotencyKey is not null)
        {
            var existingId = await _context.SAPAuthorizationRequests
                .AsNoTracking()
                .Where(r => r.IdempotencyKey == idempotencyKey && r.EmployeePsNo == employee.PsNo)
                .Select(r => (int?)r.RequestID)
                .SingleOrDefaultAsync(cancellationToken);

            if (existingId.HasValue)
            {
                _logger.LogInformation("Duplicate submission detected for IdempotencyKey {Key}; returning RequestID {RequestId}.", idempotencyKey, existingId.Value);
                return ServiceResult<int>.Ok(existingId.Value);
            }
        }

        if (input.Remarks is not null && input.Remarks.Length > AppConstants.MaxRemarksLength)
        {
            return ServiceResult<int>.Fail("Remarks cannot exceed 500 characters.", "Input.Remarks");
        }

        var currency = string.IsNullOrWhiteSpace(input.Currency) ? "All" : input.Currency.Trim();
        if (!AppConstants.ValidCurrencies.Contains(currency, StringComparer.OrdinalIgnoreCase))
        {
            return ServiceResult<int>.Fail("Please select a valid currency.", "Input.Currency");
        }

        // Validate active master records & relational integrity
        var requestTypeValid = input.RequestTypeID.HasValue && await _context.RequestTypes
            .AsNoTracking()
            .AnyAsync(x => x.RequestTypeID == input.RequestTypeID.Value && x.IsActive, cancellationToken);
        if (!requestTypeValid)
        {
            return ServiceResult<int>.Fail("Please select a valid request type.", "Input.RequestTypeID");
        }

        var companyValid = input.CompanyID.HasValue && await _context.Companies
            .AsNoTracking()
            .AnyAsync(x => x.CompanyID == input.CompanyID.Value && x.IsActive, cancellationToken);
        if (!companyValid)
        {
            return ServiceResult<int>.Fail("Please select a valid company.", "Input.CompanyID");
        }

        var moduleValid = input.ModuleID.HasValue && await _context.SAPModules
            .AsNoTracking()
            .AnyAsync(x => x.ModuleID == input.ModuleID.Value && x.IsActive, cancellationToken);
        if (!moduleValid)
        {
            return ServiceResult<int>.Fail("Please select a valid SAP module.", "Input.ModuleID");
        }

        var processValid = input.ProcessID.HasValue && await _context.Processes
            .AsNoTracking()
            .AnyAsync(x => x.ProcessID == input.ProcessID.Value && x.ModuleID == input.ModuleID!.Value && x.IsActive, cancellationToken);
        if (!processValid)
        {
            return ServiceResult<int>.Fail("The selected process does not belong to the selected SAP module.", "Input.ProcessID");
        }

        // Authoritative server-side approver resolution:
        // 1. Prefer dedicated employee routing mapping (AssignedPowerUserPsNo / AssignedHodPsNo)
        // 2. Fall back to dbo.PowerUser (by ProcessID) and dbo.HODAssignment (by CompanyID, DepartmentID)
        var employeeRouting = await _context.Employees
            .AsNoTracking()
            .Where(e => e.PsNo == employee.PsNo && e.IsActive)
            .Select(e => new { e.AssignedPowerUserPsNo, e.AssignedHodPsNo })
            .SingleOrDefaultAsync(cancellationToken);

        ApproverViewModel? powerUserApprover = null;
        if (!string.IsNullOrWhiteSpace(employeeRouting?.AssignedPowerUserPsNo))
        {
            powerUserApprover = await _context.Employees
                .AsNoTracking()
                .Where(e => e.PsNo == employeeRouting.AssignedPowerUserPsNo && e.IsActive)
                .Select(e => new ApproverViewModel { PsNo = e.PsNo, Name = e.Name })
                .SingleOrDefaultAsync(cancellationToken);
        }
        if (powerUserApprover is null)
        {
            var powerUserResult = await _masterDataService.GetPowerUserByProcessAsync(input.ProcessID!.Value, cancellationToken);
            if (!powerUserResult.Success || powerUserResult.Approver is null)
            {
                _logger.LogWarning("Fail-closed: no active Power User configured for ProcessID {ProcessId} (requester PsNo {PsNo}).", input.ProcessID!.Value, employee.PsNo);
                return ServiceResult<int>.Fail(powerUserResult.ErrorMessage ?? "No active Power User is configured for the selected process.", "Input.ProcessID");
            }
            powerUserApprover = powerUserResult.Approver;
        }

        ApproverViewModel? hodApprover = null;
        if (!string.IsNullOrWhiteSpace(employeeRouting?.AssignedHodPsNo))
        {
            hodApprover = await _context.Employees
                .AsNoTracking()
                .Where(e => e.PsNo == employeeRouting.AssignedHodPsNo && e.IsActive)
                .Select(e => new ApproverViewModel { PsNo = e.PsNo, Name = e.Name })
                .SingleOrDefaultAsync(cancellationToken);
        }
        if (hodApprover is null)
        {
            var hodResult = await _masterDataService.GetHODByOrganizationAsync(
                input.CompanyID!.Value,
                employee.DepartmentID,
                cancellationToken);
            if (!hodResult.Success || hodResult.Approver is null)
            {
                _logger.LogWarning("Fail-closed: no active HOD configured for CompanyID {CompanyId}, DepartmentID {DepartmentId} (requester PsNo {PsNo}).", input.CompanyID!.Value, employee.DepartmentID, employee.PsNo);
                return ServiceResult<int>.Fail(hodResult.ErrorMessage ?? "No active HOD is configured for the selected organization.", "Input.CompanyID");
            }
            hodApprover = hodResult.Approver;
        }

        // Validate optional attachment before saving anything
        var attachmentValidation = _attachmentService.ValidateAttachment(input.Attachment);
        if (!attachmentValidation.Succeeded)
        {
            return ServiceResult<int>.Fail(attachmentValidation.ErrorMessage ?? "Invalid attachment.", "Input.Attachment");
        }

        SavedAttachmentInfo? savedFile = null;
        if (input.Attachment is not null)
        {
            try
            {
                savedFile = await _attachmentService.SaveToPrivateStorageAsync(input.Attachment, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Attachment storage failed during request submission for PsNo {PsNo}.", employee.PsNo);
                return ServiceResult<int>.Fail("Unable to store the uploaded attachment. Please try again.", "Input.Attachment");
            }
        }

        var now = DateTime.UtcNow;
        var entity = new SAPAuthorizationRequest
        {
            RequestTypeID = input.RequestTypeID!.Value,
            EmployeePsNo = employee.PsNo,
            DepartmentID = employee.DepartmentID,
            CompanyID = input.CompanyID!.Value,
            ModuleID = input.ModuleID!.Value,
            ProcessID = input.ProcessID!.Value,
            PowerUserPsNo = powerUserApprover.PsNo,
            HODPsNo = hodApprover.PsNo,
            CurrentApproverPsNo = powerUserApprover.PsNo,
            // Preserve exact leading zeros in SAP codes (only trim outer whitespace if present)
            Plant = NormalizeOptionalText(input.Plant),
            PurchasingGroup = NormalizeOptionalText(input.PurchasingGroup),
            ProfitCenter = NormalizeOptionalText(input.ProfitCenter),
            CostCenter = NormalizeOptionalText(input.CostCenter),
            Currency = currency,
            Remarks = input.Remarks?.Trim(),
            RequestStatus = RequestStatuses.PendingPowerUser,
            IdempotencyKey = idempotencyKey,
            CreatedDate = now,
            UpdatedDate = now
        };

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            _context.SAPAuthorizationRequests.Add(entity);
            await _context.SaveChangesAsync(cancellationToken);

            var powerUserApproval = new RequestApproval
            {
                RequestID = entity.RequestID,
                ApproverRole = ApproverRoles.PowerUser,
                ApproverPsNo = powerUserApprover.PsNo,
                ApprovalStatus = ApprovalStatuses.Pending,
                CreatedDate = now
            };
            _context.RequestApprovals.Add(powerUserApproval);

            if (savedFile is not null)
            {
                _context.RequestAttachments.Add(new RequestAttachment
                {
                    RequestID = entity.RequestID,
                    OriginalFileName = savedFile.OriginalFileName,
                    StoredFileName = savedFile.StoredFileName,
                    ContentType = savedFile.ContentType,
                    FileExtension = savedFile.FileExtension,
                    FileSizeBytes = savedFile.FileSizeBytes,
                    StoragePath = savedFile.StoragePath,
                    UploadedByPsNo = employee.PsNo,
                    UploadedDate = now
                });
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation("SAP Authorization Request #{RequestId} submitted by PsNo {PsNo}.", entity.RequestID, employee.PsNo);
        }
        catch (DbUpdateException ex) when (idempotencyKey is not null)
        {
            await transaction.RollbackAsync(CancellationToken.None);
            if (savedFile is not null) _attachmentService.DeleteFileSafe(savedFile.StoragePath);

            var existingId = await _context.SAPAuthorizationRequests
                .AsNoTracking()
                .Where(r => r.IdempotencyKey == idempotencyKey && r.EmployeePsNo == employee.PsNo)
                .Select(r => (int?)r.RequestID)
                .SingleOrDefaultAsync(cancellationToken);

            if (existingId.HasValue)
            {
                return ServiceResult<int>.Ok(existingId.Value);
            }

            _logger.LogError(ex, "Database error submitting SAP Authorization Request for PsNo {PsNo}.", employee.PsNo);
            return ServiceResult<int>.Fail("Unable to submit the request. Please try again.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(CancellationToken.None);
            if (savedFile is not null) _attachmentService.DeleteFileSafe(savedFile.StoragePath);

            _logger.LogError(ex, "Unexpected error submitting SAP Authorization Request for PsNo {PsNo}.", employee.PsNo);
            return ServiceResult<int>.Fail("Unable to submit the request. Please try again.");
        }

        // Send email notification strictly AFTER transaction commit
        string? warning = null;
        try
        {
            var details = await BuildDetailsViewModelAsync(entity.RequestID, employee, cancellationToken);
            var approverEmails = await _context.Employees
                .AsNoTracking()
                .Where(e => e.PsNo == entity.PowerUserPsNo || e.PsNo == entity.HODPsNo)
                .ToDictionaryAsync(e => e.PsNo, e => e.Email, StringComparer.OrdinalIgnoreCase, cancellationToken);

            if (details is not null &&
                approverEmails.TryGetValue(entity.PowerUserPsNo, out var puEmail) &&
                approverEmails.TryGetValue(entity.HODPsNo, out var hodEmail))
            {
                var sent = await _emailService.SendRequestSubmittedAsync(details, puEmail, hodEmail, cancellationToken);
                if (!sent)
                {
                    warning = "Your request has been saved, but the email notification could not be sent.";
                }
            }
            else
            {
                warning = "Your request has been saved, but the email notification could not be sent.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Email notification failed after committing RequestID {RequestId}.", entity.RequestID);
            warning = "Your request has been saved, but the email notification could not be sent.";
        }

        return ServiceResult<int>.Ok(entity.RequestID, warning);
    }

    public async Task<PagedResult<RequestStatusViewModel>> GetEmployeeRequestsAsync(
        string employeePsNo,
        RequestQueryFilter filter,
        CancellationToken cancellationToken = default)
    {
        var pageNumber = Math.Max(1, filter.PageNumber);
        var pageSize = Math.Clamp(filter.PageSize, 5, 100);

        var query = _context.SAPAuthorizationRequests
            .AsNoTracking()
            .Where(r => r.EmployeePsNo == employeePsNo);

        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            query = query.Where(r => r.RequestStatus == filter.Status);
        }

        if (filter.FromDate.HasValue)
        {
            var fromUtc = filter.FromDate.Value.Date;
            query = query.Where(r => r.CreatedDate >= fromUtc);
        }

        if (filter.ToDate.HasValue)
        {
            var toExclusive = filter.ToDate.Value.Date.AddDays(1);
            query = query.Where(r => r.CreatedDate < toExclusive);
        }

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.Trim();
            if (int.TryParse(term.TrimStart('#'), out var reqId))
            {
                query = query.Where(r =>
                    r.RequestID == reqId ||
                    r.Company!.CompanyName.Contains(term) ||
                    r.Module!.ModuleName.Contains(term) ||
                    r.Process!.ProcessName.Contains(term));
            }
            else
            {
                query = query.Where(r =>
                    r.RequestType!.RequestTypeName.Contains(term) ||
                    r.Company!.CompanyName.Contains(term) ||
                    r.Module!.ModuleName.Contains(term) ||
                    r.Module!.ModuleCode.Contains(term) ||
                    r.Process!.ProcessName.Contains(term));
            }
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(r => r.CreatedDate)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new RequestStatusViewModel
            {
                RequestID = r.RequestID,
                RequestTypeName = r.RequestType!.RequestTypeName,
                EmployeePsNo = r.EmployeePsNo,
                EmployeeName = r.Employee!.Name,
                CompanyName = r.Company!.CompanyName,
                ModuleName = $"{r.Module!.ModuleCode} - {r.Module.ModuleName}",
                ProcessName = r.Process!.ProcessName,
                PowerUserPsNo = r.PowerUserPsNo,
                PowerUserName = r.PowerUser!.Name,
                HODPsNo = r.HODPsNo,
                HODName = r.HOD!.Name,
                CurrentApproverPsNo = r.CurrentApproverPsNo,
                RequestStatus = r.RequestStatus,
                CreatedDate = r.CreatedDate,
                UpdatedDate = r.UpdatedDate,
                CompletedDate = r.CompletedDate
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<RequestStatusViewModel>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public Task<RequestDetailsViewModel?> GetAuthorizedRequestDetailsAsync(
        int requestId,
        EmployeeProfileViewModel currentUser,
        CancellationToken cancellationToken = default)
    {
        return BuildDetailsViewModelAsync(requestId, currentUser, cancellationToken);
    }

    public async Task<ReportsSummaryViewModel> GetReportsSummaryAsync(
        EmployeeProfileViewModel currentUser,
        CancellationToken cancellationToken = default)
    {
        var query = _context.SAPAuthorizationRequests.AsNoTracking();

        if (!currentUser.IsAdmin)
        {
            query = query.Where(r =>
                r.EmployeePsNo == currentUser.PsNo ||
                r.PowerUserPsNo == currentUser.PsNo ||
                r.HODPsNo == currentUser.PsNo);
        }

        var total = await query.CountAsync(cancellationToken);
        var pendingPu = await query.CountAsync(r => r.RequestStatus == RequestStatuses.PendingPowerUser, cancellationToken);
        var pendingHod = await query.CountAsync(r => r.RequestStatus == RequestStatuses.PendingHOD, cancellationToken);
        var approved = await query.CountAsync(r => r.RequestStatus == RequestStatuses.Approved, cancellationToken);
        var rejected = await query.CountAsync(r =>
            r.RequestStatus == RequestStatuses.RejectedByPowerUser ||
            r.RequestStatus == RequestStatuses.RejectedByHOD,
            cancellationToken);

        var byModule = await query
            .GroupBy(r => new { r.Module!.ModuleCode, r.Module.ModuleName })
            .Select(g => new ModuleBreakdownItem
            {
                ModuleName = $"{g.Key.ModuleCode} - {g.Key.ModuleName}",
                Count = g.Count()
            })
            .OrderByDescending(x => x.Count)
            .Take(8)
            .ToListAsync(cancellationToken);

        var byCompany = await query
            .GroupBy(r => r.Company!.CompanyName)
            .Select(g => new CompanyBreakdownItem
            {
                CompanyName = g.Key,
                Count = g.Count()
            })
            .OrderByDescending(x => x.Count)
            .Take(8)
            .ToListAsync(cancellationToken);

        return new ReportsSummaryViewModel
        {
            TotalRequests = total,
            PendingPowerUserCount = pendingPu,
            PendingHODCount = pendingHod,
            ApprovedCount = approved,
            RejectedCount = rejected,
            ByModule = byModule,
            ByCompany = byCompany
        };
    }

    internal async Task<RequestDetailsViewModel?> BuildDetailsViewModelAsync(
        int requestId,
        EmployeeProfileViewModel currentUser,
        CancellationToken cancellationToken)
    {
        var req = await _context.SAPAuthorizationRequests
            .AsNoTracking()
            .Include(r => r.RequestType)
            .Include(r => r.Employee)
            .Include(r => r.Department)
            .Include(r => r.Company)
            .Include(r => r.Module)
            .Include(r => r.Process)
            .Include(r => r.PowerUser)
            .Include(r => r.HOD)
            .Include(r => r.Approvals)
                .ThenInclude(a => a.Approver)
            .Include(r => r.Attachments)
            .SingleOrDefaultAsync(r => r.RequestID == requestId, cancellationToken);

        if (req is null)
        {
            return null;
        }

        var isOwner = string.Equals(req.EmployeePsNo, currentUser.PsNo, StringComparison.OrdinalIgnoreCase);
        var isPowerUser = string.Equals(req.PowerUserPsNo, currentUser.PsNo, StringComparison.OrdinalIgnoreCase);
        var isHodAssigned = string.Equals(req.HODPsNo, currentUser.PsNo, StringComparison.OrdinalIgnoreCase);
        var isHodStageReached = req.RequestStatus is RequestStatuses.PendingHOD or RequestStatuses.Approved or RequestStatuses.RejectedByHOD;

        if (!isOwner && !isPowerUser && !(isHodAssigned && isHodStageReached) && !currentUser.IsAdmin)
        {
            _logger.LogWarning("Unauthorized access attempt to RequestID {RequestId} by PsNo {PsNo}.", requestId, currentUser.PsNo);
            return null;
        }

        var puApproval = req.Approvals.FirstOrDefault(a => a.ApproverRole == ApproverRoles.PowerUser);
        var hodApproval = req.Approvals.FirstOrDefault(a => a.ApproverRole == ApproverRoles.HOD);

        var timeline = new List<ApprovalStageViewModel>
        {
            new()
            {
                StageName = "Employee Submission",
                AssignedName = req.Employee?.Name ?? req.EmployeePsNo,
                AssignedPsNo = req.EmployeePsNo,
                Status = "Submitted",
                ActionDate = req.CreatedDate,
                Comments = req.Remarks
            },
            new()
            {
                StageName = "Power User Verification",
                ApproverRole = ApproverRoles.PowerUser,
                AssignedName = puApproval?.Approver?.Name ?? req.PowerUser?.Name ?? req.PowerUserPsNo,
                AssignedPsNo = puApproval?.ApproverPsNo ?? req.PowerUserPsNo,
                Status = puApproval?.ApprovalStatus ?? ApprovalStatuses.Pending,
                ActionDate = puApproval?.ActionDate,
                Comments = puApproval?.Comments
            },
            new()
            {
                StageName = "HOD Final Approval",
                ApproverRole = ApproverRoles.HOD,
                AssignedName = hodApproval?.Approver?.Name ?? req.HOD?.Name ?? req.HODPsNo,
                AssignedPsNo = hodApproval?.ApproverPsNo ?? req.HODPsNo,
                Status = req.RequestStatus == RequestStatuses.RejectedByPowerUser
                    ? "NotReached"
                    : (hodApproval?.ApprovalStatus ?? ApprovalStatuses.Pending),
                ActionDate = hodApproval?.ActionDate,
                Comments = hodApproval?.Comments
            }
        };

        string? activeRole = null;
        if (req.RequestStatus == RequestStatuses.PendingPowerUser &&
            string.Equals(req.CurrentApproverPsNo, currentUser.PsNo, StringComparison.OrdinalIgnoreCase) &&
            isPowerUser)
        {
            activeRole = ApproverRoles.PowerUser;
        }
        else if (req.RequestStatus == RequestStatuses.PendingHOD &&
                 string.Equals(req.CurrentApproverPsNo, currentUser.PsNo, StringComparison.OrdinalIgnoreCase) &&
                 isHodAssigned)
        {
            activeRole = ApproverRoles.HOD;
        }

        return new RequestDetailsViewModel
        {
            RequestID = req.RequestID,
            RequestTypeName = req.RequestType?.RequestTypeName ?? string.Empty,
            EmployeePsNo = req.EmployeePsNo,
            EmployeeName = req.Employee?.Name ?? string.Empty,
            EmployeeEmail = req.Employee?.Email ?? string.Empty,
            DepartmentName = req.Department?.DepartmentName ?? string.Empty,
            CompanyName = req.Company?.CompanyName ?? string.Empty,
            ModuleName = $"{req.Module?.ModuleCode} - {req.Module?.ModuleName}",
            ProcessName = req.Process?.ProcessName ?? string.Empty,
            PowerUserPsNo = req.PowerUserPsNo,
            PowerUserName = req.PowerUser?.Name ?? string.Empty,
            HODPsNo = req.HODPsNo,
            HODName = req.HOD?.Name ?? string.Empty,
            CurrentApproverPsNo = req.CurrentApproverPsNo,
            Plant = req.Plant,
            PurchasingGroup = req.PurchasingGroup,
            ProfitCenter = req.ProfitCenter,
            CostCenter = req.CostCenter,
            Currency = req.Currency,
            Remarks = req.Remarks,
            RequestStatus = req.RequestStatus,
            CreatedDate = req.CreatedDate,
            UpdatedDate = req.UpdatedDate,
            CompletedDate = req.CompletedDate,
            CanApproveOrReject = activeRole is not null,
            ActiveApproverRole = activeRole,
            Timeline = timeline,
            Attachments = req.Attachments
                .OrderByDescending(a => a.UploadedDate)
                .Select(a => new AttachmentViewModel
                {
                    AttachmentID = a.AttachmentID,
                    OriginalFileName = a.OriginalFileName,
                    ContentType = a.ContentType,
                    FileSizeBytes = a.FileSizeBytes,
                    UploadedDate = a.UploadedDate
                })
                .ToList()
        };
    }

    private static string? NormalizeOptionalText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        return value.Trim();
    }
}
