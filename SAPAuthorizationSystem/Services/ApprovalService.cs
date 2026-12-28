using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SAPAuthorizationSystem.Constants;
using SAPAuthorizationSystem.Data;
using SAPAuthorizationSystem.Models;
using SAPAuthorizationSystem.Services.Interfaces;
using SAPAuthorizationSystem.ViewModels;

namespace SAPAuthorizationSystem.Services;

public class ApprovalService : IApprovalService
{
    private readonly ApplicationDbContext _context;
    private readonly RequestService _requestService;
    private readonly IEmailService _emailService;
    private readonly ILogger<ApprovalService> _logger;

    public ApprovalService(
        ApplicationDbContext context,
        RequestService requestService,
        IEmailService emailService,
        ILogger<ApprovalService> logger)
    {
        _context = context;
        _requestService = requestService;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<PagedResult<RequestStatusViewModel>> GetApproverRequestsAsync(
        string approverPsNo,
        string? statusFilter,
        string? searchTerm,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 5, 100);

        // Power Users see requests assigned to them; HODs only see requests once forwarded (or completed after reaching HOD).
        var query = _context.SAPAuthorizationRequests
            .AsNoTracking()
            .Where(r =>
                r.PowerUserPsNo == approverPsNo ||
                (r.HODPsNo == approverPsNo && r.RequestStatus != RequestStatuses.PendingPowerUser && r.RequestStatus != RequestStatuses.RejectedByPowerUser));

        if (!string.IsNullOrWhiteSpace(statusFilter) && !string.Equals(statusFilter, "All", StringComparison.OrdinalIgnoreCase))
        {
            query = statusFilter switch
            {
                "Pending" => query.Where(r =>
                    r.CurrentApproverPsNo == approverPsNo &&
                    (r.RequestStatus == RequestStatuses.PendingPowerUser || r.RequestStatus == RequestStatuses.PendingHOD)),
                "Approved" => query.Where(r => r.RequestStatus == RequestStatuses.Approved ||
                                               r.Approvals.Any(a => a.ApproverPsNo == approverPsNo && a.ApprovalStatus == ApprovalStatuses.Approved)),
                "Rejected" => query.Where(r =>
                    r.RequestStatus == RequestStatuses.RejectedByPowerUser ||
                    r.RequestStatus == RequestStatuses.RejectedByHOD),
                _ => query.Where(r => r.RequestStatus == statusFilter)
            };
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim();
            if (int.TryParse(term.TrimStart('#'), out var reqId))
            {
                query = query.Where(r =>
                    r.RequestID == reqId ||
                    r.EmployeePsNo.Contains(term) ||
                    r.Employee!.Name.Contains(term));
            }
            else
            {
                query = query.Where(r =>
                    r.EmployeePsNo.Contains(term) ||
                    r.Employee!.Name.Contains(term) ||
                    r.Company!.CompanyName.Contains(term) ||
                    r.Module!.ModuleName.Contains(term) ||
                    r.Process!.ProcessName.Contains(term));
            }
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(r => r.CurrentApproverPsNo == approverPsNo)
            .ThenByDescending(r => r.UpdatedDate)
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
                CompletedDate = r.CompletedDate,
                CanCurrentUserAct =
                    (r.RequestStatus == RequestStatuses.PendingPowerUser && r.PowerUserPsNo == approverPsNo && r.CurrentApproverPsNo == approverPsNo) ||
                    (r.RequestStatus == RequestStatuses.PendingHOD && r.HODPsNo == approverPsNo && r.CurrentApproverPsNo == approverPsNo),
                ActionRole = r.RequestStatus == RequestStatuses.PendingPowerUser && r.PowerUserPsNo == approverPsNo
                    ? ApproverRoles.PowerUser
                    : (r.RequestStatus == RequestStatuses.PendingHOD && r.HODPsNo == approverPsNo ? ApproverRoles.HOD : null)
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

    public async Task<ServiceResult<RequestDetailsViewModel>> ApproveAsync(
        int requestId,
        EmployeeProfileViewModel approver,
        string? comments,
        CancellationToken cancellationToken = default)
    {
        if (comments is not null && comments.Length > AppConstants.MaxRemarksLength)
        {
            return ServiceResult<RequestDetailsViewModel>.Fail("Comments cannot exceed 500 characters.", "ApprovalInput.Comments");
        }

        var trimmedComments = string.IsNullOrWhiteSpace(comments) ? null : comments.Trim();
        var now = DateTime.UtcNow;
        string actedRole;
        string hodPsNo = string.Empty;

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var req = await _context.SAPAuthorizationRequests
                .AsNoTracking()
                .SingleOrDefaultAsync(r => r.RequestID == requestId, cancellationToken);

            if (req is null)
            {
                return ServiceResult<RequestDetailsViewModel>.Fail("Request not found.");
            }

            // Separation of Duties (SoD): prevent self-approval / self-rejection
            if (string.Equals(req.EmployeePsNo, approver.PsNo, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Self-action attempt blocked on RequestID {RequestId} by PsNo {PsNo}.", requestId, approver.PsNo);
                return ServiceResult<RequestDetailsViewModel>.Fail("You cannot approve or reject your own authorization request.");
            }

            if (req.RequestStatus == RequestStatuses.PendingPowerUser)
            {
                if (!string.Equals(req.PowerUserPsNo, approver.PsNo, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(req.CurrentApproverPsNo, approver.PsNo, StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning("Unauthorized Power User approval attempt on RequestID {RequestId} by PsNo {PsNo}.", requestId, approver.PsNo);
                    return ServiceResult<RequestDetailsViewModel>.Fail("You are not authorized to approve this request.");
                }

                // Conditional atomic update prevents race conditions between concurrent approve/reject calls
                var approvalUpdated = await _context.RequestApprovals
                    .Where(a => a.RequestID == requestId &&
                                a.ApproverRole == ApproverRoles.PowerUser &&
                                a.ApproverPsNo == approver.PsNo &&
                                a.ApprovalStatus == ApprovalStatuses.Pending)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(a => a.ApprovalStatus, ApprovalStatuses.Approved)
                        .SetProperty(a => a.Comments, trimmedComments)
                        .SetProperty(a => a.ActionDate, now),
                        cancellationToken);

                if (approvalUpdated != 1)
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                    return ServiceResult<RequestDetailsViewModel>.Fail("This request has already been processed.");
                }

                var reqUpdated = await _context.SAPAuthorizationRequests
                    .Where(r => r.RequestID == requestId &&
                                r.RequestStatus == RequestStatuses.PendingPowerUser &&
                                r.CurrentApproverPsNo == approver.PsNo)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(r => r.RequestStatus, RequestStatuses.PendingHOD)
                        .SetProperty(r => r.CurrentApproverPsNo, req.HODPsNo)
                        .SetProperty(r => r.UpdatedDate, now),
                        cancellationToken);

                if (reqUpdated != 1)
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                    return ServiceResult<RequestDetailsViewModel>.Fail("This request has already been processed.");
                }

                _context.RequestApprovals.Add(new RequestApproval
                {
                    RequestID = requestId,
                    ApproverRole = ApproverRoles.HOD,
                    ApproverPsNo = req.HODPsNo,
                    ApprovalStatus = ApprovalStatuses.Pending,
                    CreatedDate = now
                });

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                actedRole = ApproverRoles.PowerUser;
                hodPsNo = req.HODPsNo;
                _logger.LogInformation("RequestID {RequestId} approved by Power User {PsNo} and forwarded to HOD {HodPsNo}.", requestId, approver.PsNo, req.HODPsNo);
            }
            else if (req.RequestStatus == RequestStatuses.PendingHOD)
            {
                if (!string.Equals(req.HODPsNo, approver.PsNo, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(req.CurrentApproverPsNo, approver.PsNo, StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning("Unauthorized HOD approval attempt on RequestID {RequestId} by PsNo {PsNo}.", requestId, approver.PsNo);
                    return ServiceResult<RequestDetailsViewModel>.Fail("You are not authorized to approve this request.");
                }

                // Double-verify that Power User approval already succeeded
                var powerUserApproved = await _context.RequestApprovals
                    .AsNoTracking()
                    .AnyAsync(a => a.RequestID == requestId &&
                                   a.ApproverRole == ApproverRoles.PowerUser &&
                                   a.ApprovalStatus == ApprovalStatuses.Approved,
                        cancellationToken);

                if (!powerUserApproved)
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                    return ServiceResult<RequestDetailsViewModel>.Fail("Power User verification must be completed before HOD approval.");
                }

                var approvalUpdated = await _context.RequestApprovals
                    .Where(a => a.RequestID == requestId &&
                                a.ApproverRole == ApproverRoles.HOD &&
                                a.ApproverPsNo == approver.PsNo &&
                                a.ApprovalStatus == ApprovalStatuses.Pending)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(a => a.ApprovalStatus, ApprovalStatuses.Approved)
                        .SetProperty(a => a.Comments, trimmedComments)
                        .SetProperty(a => a.ActionDate, now),
                        cancellationToken);

                if (approvalUpdated != 1)
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                    return ServiceResult<RequestDetailsViewModel>.Fail("This request has already been processed.");
                }

                var reqUpdated = await _context.SAPAuthorizationRequests
                    .Where(r => r.RequestID == requestId &&
                                r.RequestStatus == RequestStatuses.PendingHOD &&
                                r.CurrentApproverPsNo == approver.PsNo)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(r => r.RequestStatus, RequestStatuses.Approved)
                        .SetProperty(r => r.CurrentApproverPsNo, (string?)null)
                        .SetProperty(r => r.UpdatedDate, now)
                        .SetProperty(r => r.CompletedDate, now),
                        cancellationToken);

                if (reqUpdated != 1)
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                    return ServiceResult<RequestDetailsViewModel>.Fail("This request has already been processed.");
                }

                await transaction.CommitAsync(cancellationToken);
                actedRole = ApproverRoles.HOD;
                _logger.LogInformation("RequestID {RequestId} received final approval by HOD {PsNo}.", requestId, approver.PsNo);
            }
            else
            {
                return ServiceResult<RequestDetailsViewModel>.Fail("This request has already been processed.");
            }
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(CancellationToken.None);
            _logger.LogError(ex, "Database error approving RequestID {RequestId} by PsNo {PsNo}.", requestId, approver.PsNo);
            return ServiceResult<RequestDetailsViewModel>.Fail("Unable to process approval right now. Please try again.");
        }

        // Send emails strictly AFTER transaction commit
        var updatedDetails = await _requestService.BuildDetailsViewModelAsync(requestId, approver, cancellationToken);
        string? warning = null;

        if (updatedDetails is not null)
        {
            try
            {
                bool sent;
                if (actedRole == ApproverRoles.PowerUser)
                {
                    var hodEmail = await _context.Employees
                        .AsNoTracking()
                        .Where(e => e.PsNo == hodPsNo)
                        .Select(e => e.Email)
                        .SingleOrDefaultAsync(cancellationToken);

                    sent = !string.IsNullOrWhiteSpace(hodEmail) &&
                           await _emailService.SendPowerUserApprovedAsync(updatedDetails, hodEmail, cancellationToken);
                }
                else
                {
                    sent = await _emailService.SendFinalApprovedAsync(updatedDetails, cancellationToken);
                }

                if (!sent)
                {
                    warning = "Approval has been saved, but the email notification could not be sent.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Email notification failed after approving RequestID {RequestId}.", requestId);
                warning = "Approval has been saved, but the email notification could not be sent.";
            }
        }

        return ServiceResult<RequestDetailsViewModel>.Ok(updatedDetails!, warning);
    }

    public async Task<ServiceResult<RequestDetailsViewModel>> RejectAsync(
        int requestId,
        EmployeeProfileViewModel approver,
        string? comments,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(comments))
        {
            return ServiceResult<RequestDetailsViewModel>.Fail("Please provide a reason for rejecting this request.", "ApprovalInput.Comments");
        }

        if (comments.Length > AppConstants.MaxRemarksLength)
        {
            return ServiceResult<RequestDetailsViewModel>.Fail("Comments cannot exceed 500 characters.", "ApprovalInput.Comments");
        }

        var trimmedComments = comments.Trim();
        var now = DateTime.UtcNow;
        string actedRole;

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var req = await _context.SAPAuthorizationRequests
                .AsNoTracking()
                .SingleOrDefaultAsync(r => r.RequestID == requestId, cancellationToken);

            if (req is null)
            {
                return ServiceResult<RequestDetailsViewModel>.Fail("Request not found.");
            }

            // Separation of Duties (SoD): prevent self-approval / self-rejection
            if (string.Equals(req.EmployeePsNo, approver.PsNo, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Self-action attempt blocked on RequestID {RequestId} by PsNo {PsNo}.", requestId, approver.PsNo);
                return ServiceResult<RequestDetailsViewModel>.Fail("You cannot approve or reject your own authorization request.");
            }

            if (req.RequestStatus == RequestStatuses.PendingPowerUser)
            {
                if (!string.Equals(req.PowerUserPsNo, approver.PsNo, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(req.CurrentApproverPsNo, approver.PsNo, StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning("Unauthorized Power User rejection attempt on RequestID {RequestId} by PsNo {PsNo}.", requestId, approver.PsNo);
                    return ServiceResult<RequestDetailsViewModel>.Fail("You are not authorized to reject this request.");
                }

                var approvalUpdated = await _context.RequestApprovals
                    .Where(a => a.RequestID == requestId &&
                                a.ApproverRole == ApproverRoles.PowerUser &&
                                a.ApproverPsNo == approver.PsNo &&
                                a.ApprovalStatus == ApprovalStatuses.Pending)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(a => a.ApprovalStatus, ApprovalStatuses.Rejected)
                        .SetProperty(a => a.Comments, trimmedComments)
                        .SetProperty(a => a.ActionDate, now),
                        cancellationToken);

                if (approvalUpdated != 1)
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                    return ServiceResult<RequestDetailsViewModel>.Fail("This request has already been processed.");
                }

                // Do NOT create an HOD approval record when rejected by Power User
                var reqUpdated = await _context.SAPAuthorizationRequests
                    .Where(r => r.RequestID == requestId &&
                                r.RequestStatus == RequestStatuses.PendingPowerUser &&
                                r.CurrentApproverPsNo == approver.PsNo)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(r => r.RequestStatus, RequestStatuses.RejectedByPowerUser)
                        .SetProperty(r => r.CurrentApproverPsNo, (string?)null)
                        .SetProperty(r => r.UpdatedDate, now)
                        .SetProperty(r => r.CompletedDate, now),
                        cancellationToken);

                if (reqUpdated != 1)
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                    return ServiceResult<RequestDetailsViewModel>.Fail("This request has already been processed.");
                }

                await transaction.CommitAsync(cancellationToken);
                actedRole = ApproverRoles.PowerUser;
                _logger.LogInformation("RequestID {RequestId} rejected by Power User {PsNo}.", requestId, approver.PsNo);
            }
            else if (req.RequestStatus == RequestStatuses.PendingHOD)
            {
                if (!string.Equals(req.HODPsNo, approver.PsNo, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(req.CurrentApproverPsNo, approver.PsNo, StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning("Unauthorized HOD rejection attempt on RequestID {RequestId} by PsNo {PsNo}.", requestId, approver.PsNo);
                    return ServiceResult<RequestDetailsViewModel>.Fail("You are not authorized to reject this request.");
                }

                var approvalUpdated = await _context.RequestApprovals
                    .Where(a => a.RequestID == requestId &&
                                a.ApproverRole == ApproverRoles.HOD &&
                                a.ApproverPsNo == approver.PsNo &&
                                a.ApprovalStatus == ApprovalStatuses.Pending)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(a => a.ApprovalStatus, ApprovalStatuses.Rejected)
                        .SetProperty(a => a.Comments, trimmedComments)
                        .SetProperty(a => a.ActionDate, now),
                        cancellationToken);

                if (approvalUpdated != 1)
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                    return ServiceResult<RequestDetailsViewModel>.Fail("This request has already been processed.");
                }

                var reqUpdated = await _context.SAPAuthorizationRequests
                    .Where(r => r.RequestID == requestId &&
                                r.RequestStatus == RequestStatuses.PendingHOD &&
                                r.CurrentApproverPsNo == approver.PsNo)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(r => r.RequestStatus, RequestStatuses.RejectedByHOD)
                        .SetProperty(r => r.CurrentApproverPsNo, (string?)null)
                        .SetProperty(r => r.UpdatedDate, now)
                        .SetProperty(r => r.CompletedDate, now),
                        cancellationToken);

                if (reqUpdated != 1)
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                    return ServiceResult<RequestDetailsViewModel>.Fail("This request has already been processed.");
                }

                await transaction.CommitAsync(cancellationToken);
                actedRole = ApproverRoles.HOD;
                _logger.LogInformation("RequestID {RequestId} rejected by HOD {PsNo}.", requestId, approver.PsNo);
            }
            else
            {
                return ServiceResult<RequestDetailsViewModel>.Fail("This request has already been processed.");
            }
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(CancellationToken.None);
            _logger.LogError(ex, "Database error rejecting RequestID {RequestId} by PsNo {PsNo}.", requestId, approver.PsNo);
            return ServiceResult<RequestDetailsViewModel>.Fail("Unable to process rejection right now. Please try again.");
        }

        // Send rejection email directly to the Employee (no CC) strictly AFTER commit
        var updatedDetails = await _requestService.BuildDetailsViewModelAsync(requestId, approver, cancellationToken);
        string? warning = null;

        if (updatedDetails is not null)
        {
            try
            {
                var sent = await _emailService.SendRejectedAsync(updatedDetails, actedRole, trimmedComments, cancellationToken);
                if (!sent)
                {
                    warning = "Rejection has been saved, but the email notification could not be sent.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Email notification failed after rejecting RequestID {RequestId}.", requestId);
                warning = "Rejection has been saved, but the email notification could not be sent.";
            }
        }

        return ServiceResult<RequestDetailsViewModel>.Ok(updatedDetails!, warning);
    }
}
