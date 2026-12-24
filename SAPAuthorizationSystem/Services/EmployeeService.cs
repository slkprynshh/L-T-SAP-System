using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SAPAuthorizationSystem.Constants;
using SAPAuthorizationSystem.Data;
using SAPAuthorizationSystem.Services.Interfaces;
using SAPAuthorizationSystem.ViewModels;

namespace SAPAuthorizationSystem.Services;

public class EmployeeService : IEmployeeService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<EmployeeService> _logger;

    public EmployeeService(ApplicationDbContext context, ILogger<EmployeeService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<EmployeeProfileViewModel?> GetByPsNoAsync(string psNo, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(psNo))
        {
            return null;
        }

        var normalized = psNo.Trim();

        return await _context.Employees
            .AsNoTracking()
            .Where(e => e.PsNo == normalized && e.IsActive)
            .Select(e => new EmployeeProfileViewModel
            {
                PsNo = e.PsNo,
                Name = e.Name,
                Email = e.Email,
                DepartmentID = e.DepartmentID,
                DepartmentName = e.Department!.DepartmentName,
                Designation = e.Designation,
                IsAdmin = e.IsAdmin
            })
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<EmployeeProfileViewModel?> ResolveAuthenticatedEmployeeAsync(
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default)
    {
        if (user.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        // 1. Prefer verified corporate PsNo claim (from Entra ID / SSO / custom claims transformation)
        var psNoClaim = user.FindFirst("psno")?.Value
                        ?? user.FindFirst("extension_PsNo")?.Value;

        if (!string.IsNullOrWhiteSpace(psNoClaim))
        {
            return await GetByPsNoAsync(psNoClaim, cancellationToken);
        }

        // 2. Fall back to verified Windows domain username mapping (DOMAIN\username)
        var identityName = user.Identity.Name;
        if (!string.IsNullOrWhiteSpace(identityName))
        {
            var exactMatch = await _context.Employees
                .AsNoTracking()
                .Where(e => e.IsActive && e.DomainUsername == identityName)
                .Select(e => new EmployeeProfileViewModel
                {
                    PsNo = e.PsNo,
                    Name = e.Name,
                    Email = e.Email,
                    DepartmentID = e.DepartmentID,
                    DepartmentName = e.Department!.DepartmentName,
                    Designation = e.Designation,
                    IsAdmin = e.IsAdmin
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (exactMatch is not null)
            {
                return exactMatch;
            }

            // If identityName contains a domain prefix (e.g. LT\20033616), also check if the bare token is PsNo
            var slashIdx = identityName.LastIndexOf('\\');
            var accountPart = slashIdx >= 0 ? identityName[(slashIdx + 1)..] : identityName;

            var byPsNo = await GetByPsNoAsync(accountPart, cancellationToken);
            if (byPsNo is not null)
            {
                return byPsNo;
            }
        }

        // 3. Fall back to verified corporate email claim
        var emailClaim = user.FindFirst(ClaimTypes.Email)?.Value
                         ?? user.FindFirst("preferred_username")?.Value;

        if (!string.IsNullOrWhiteSpace(emailClaim))
        {
            var normalizedEmail = emailClaim.Trim();
            return await _context.Employees
                .AsNoTracking()
                .Where(e => e.IsActive && e.Email == normalizedEmail)
                .Select(e => new EmployeeProfileViewModel
                {
                    PsNo = e.PsNo,
                    Name = e.Name,
                    Email = e.Email,
                    DepartmentID = e.DepartmentID,
                    DepartmentName = e.Department!.DepartmentName,
                    Designation = e.Designation,
                    IsAdmin = e.IsAdmin
                })
                .SingleOrDefaultAsync(cancellationToken);
        }

        _logger.LogWarning("Authenticated user could not be mapped to an active Employee record.");
        return null;
    }

    public async Task<int> GetPendingApprovalCountAsync(string psNo, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(psNo))
        {
            return 0;
        }

        return await _context.SAPAuthorizationRequests
            .AsNoTracking()
            .CountAsync(r =>
                r.CurrentApproverPsNo == psNo &&
                (r.RequestStatus == RequestStatuses.PendingPowerUser || r.RequestStatus == RequestStatuses.PendingHOD),
                cancellationToken);
    }
}
