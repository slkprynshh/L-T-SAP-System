using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SAPAuthorizationSystem.Constants;
using SAPAuthorizationSystem.Data;
using SAPAuthorizationSystem.Services.Interfaces;
using SAPAuthorizationSystem.ViewModels;

namespace SAPAuthorizationSystem.Pages.PowerUser;

[Authorize]
public class DashboardModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly IEmployeeService _employeeService;
    private readonly IMasterDataService _masterDataService;
    private readonly IRequestService _requestService;
    private readonly IApprovalService _approvalService;

    public DashboardModel(
        ApplicationDbContext context,
        IEmployeeService employeeService,
        IMasterDataService masterDataService,
        IRequestService requestService,
        IApprovalService approvalService)
    {
        _context = context;
        _employeeService = employeeService;
        _masterDataService = masterDataService;
        _requestService = requestService;
        _approvalService = approvalService;
    }

    [BindProperty(SupportsGet = true)] public string? SearchTerm { get; set; }
    [BindProperty(SupportsGet = true)] public int? CompanyID { get; set; }
    [BindProperty(SupportsGet = true)] public int? ModuleID { get; set; }
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? FromDate { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? ToDate { get; set; }
    [BindProperty(SupportsGet = true)] public int? SelectedId { get; set; }
    [BindProperty(SupportsGet = true)] public int PageNumber { get; set; } = 1;

    [BindProperty] public ApprovalInputModel ApprovalInput { get; set; } = new();

    public int PendingCount { get; private set; }
    public PagedResult<RequestStatusViewModel> Requests { get; private set; } = new();
    public RequestDetailsViewModel? SelectedDetails { get; private set; }
    public SelectList Companies { get; private set; } = new(Array.Empty<SelectListItem>());
    public SelectList Modules { get; private set; } = new(Array.Empty<SelectListItem>());

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var employee = await _employeeService.ResolveAuthenticatedEmployeeAsync(User, cancellationToken);
        if (employee is null)
        {
            return Forbid();
        }

        await LoadDashboardAsync(employee, cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostApproveAsync(CancellationToken cancellationToken)
    {
        var employee = await _employeeService.ResolveAuthenticatedEmployeeAsync(User, cancellationToken);
        if (employee is null)
        {
            return Forbid();
        }

        var result = await _approvalService.ApproveAsync(
            ApprovalInput.RequestID,
            employee,
            ApprovalInput.Comments,
            cancellationToken);

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Unable to approve request.";
            return RedirectToPage(new { SelectedId = ApprovalInput.RequestID, SearchTerm, CompanyID, ModuleID, Status, PageNumber });
        }

        TempData["SuccessMessage"] = $"Request #{ApprovalInput.RequestID} approved and forwarded to HOD.";
        if (!string.IsNullOrWhiteSpace(result.WarningMessage))
        {
            TempData["WarningMessage"] = result.WarningMessage;
        }

        return RedirectToPage(new { SelectedId = ApprovalInput.RequestID, SearchTerm, CompanyID, ModuleID, Status, PageNumber });
    }

    public async Task<IActionResult> OnPostRejectAsync(CancellationToken cancellationToken)
    {
        var employee = await _employeeService.ResolveAuthenticatedEmployeeAsync(User, cancellationToken);
        if (employee is null)
        {
            return Forbid();
        }

        var result = await _approvalService.RejectAsync(
            ApprovalInput.RequestID,
            employee,
            ApprovalInput.Comments,
            cancellationToken);

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Unable to reject request.";
            return RedirectToPage(new { SelectedId = ApprovalInput.RequestID, SearchTerm, CompanyID, ModuleID, Status, PageNumber });
        }

        TempData["SuccessMessage"] = $"Request #{ApprovalInput.RequestID} has been rejected.";
        if (!string.IsNullOrWhiteSpace(result.WarningMessage))
        {
            TempData["WarningMessage"] = result.WarningMessage;
        }

        return RedirectToPage(new { SelectedId = ApprovalInput.RequestID, SearchTerm, CompanyID, ModuleID, Status, PageNumber });
    }

    private async Task LoadDashboardAsync(EmployeeProfileViewModel employee, CancellationToken cancellationToken)
    {
        var companyList = await _masterDataService.GetActiveCompaniesAsync(cancellationToken);
        var moduleList = await _masterDataService.GetActiveModulesAsync(cancellationToken);
        Companies = new SelectList(companyList, nameof(DropdownItemViewModel.Id), nameof(DropdownItemViewModel.Name), CompanyID);
        Modules = new SelectList(moduleList, nameof(DropdownItemViewModel.Id), nameof(DropdownItemViewModel.Name), ModuleID);

        var baseQuery = _context.SAPAuthorizationRequests
            .AsNoTracking()
            .Where(r => r.PowerUserPsNo == employee.PsNo);

        PendingCount = await baseQuery.CountAsync(r => r.RequestStatus == RequestStatuses.PendingPowerUser, cancellationToken);

        var query = baseQuery;
        if (CompanyID.HasValue && CompanyID.Value > 0)
            query = query.Where(r => r.CompanyID == CompanyID.Value);
        if (ModuleID.HasValue && ModuleID.Value > 0)
            query = query.Where(r => r.ModuleID == ModuleID.Value);
        if (!string.IsNullOrWhiteSpace(Status))
            query = query.Where(r => r.RequestStatus == Status);
        if (FromDate.HasValue)
            query = query.Where(r => r.CreatedDate >= FromDate.Value.Date);
        if (ToDate.HasValue)
            query = query.Where(r => r.CreatedDate < ToDate.Value.Date.AddDays(1));
        if (!string.IsNullOrWhiteSpace(SearchTerm))
        {
            var term = SearchTerm.Trim();
            if (int.TryParse(term.TrimStart('#'), out var reqId))
            {
                query = query.Where(r =>
                    r.RequestID == reqId ||
                    r.EmployeePsNo.Contains(term) ||
                    r.Employee!.Name.Contains(term) ||
                    r.Process!.ProcessName.Contains(term));
            }
            else
            {
                query = query.Where(r =>
                    r.EmployeePsNo.Contains(term) ||
                    r.Employee!.Name.Contains(term) ||
                    r.Process!.ProcessName.Contains(term));
            }
        }

        var pageSize = 10;
        var page = Math.Max(1, PageNumber);
        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(r => r.RequestStatus == RequestStatuses.PendingPowerUser)
            .ThenByDescending(r => r.CreatedDate)
            .Skip((page - 1) * pageSize)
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
                CanCurrentUserAct = r.RequestStatus == RequestStatuses.PendingPowerUser && r.CurrentApproverPsNo == employee.PsNo
            })
            .ToListAsync(cancellationToken);

        Requests = new PagedResult<RequestStatusViewModel>
        {
            Items = items,
            TotalCount = total,
            PageNumber = page,
            PageSize = pageSize
        };

        var targetId = SelectedId ?? items.FirstOrDefault()?.RequestID;
        if (targetId.HasValue)
        {
            SelectedId = targetId.Value;
            SelectedDetails = await _requestService.GetAuthorizedRequestDetailsAsync(targetId.Value, employee, cancellationToken);
            ApprovalInput.RequestID = targetId.Value;
        }
    }
}
