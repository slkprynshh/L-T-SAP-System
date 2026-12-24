using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SAPAuthorizationSystem.Constants;
using SAPAuthorizationSystem.Services.Interfaces;
using SAPAuthorizationSystem.ViewModels;

namespace SAPAuthorizationSystem.Pages.Approvals;

[Authorize]
public class IndexModel : PageModel
{
    private readonly IApprovalService _approvalService;
    private readonly IEmployeeService _employeeService;

    public IndexModel(IApprovalService approvalService, IEmployeeService employeeService)
    {
        _approvalService = approvalService;
        _employeeService = employeeService;
    }

    [BindProperty(SupportsGet = true)]
    public string Status { get; set; } = "Pending";

    [BindProperty(SupportsGet = true)]
    public string? SearchTerm { get; set; }

    [BindProperty(SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    public PagedResult<RequestStatusViewModel> Results { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var employee = await _employeeService.ResolveAuthenticatedEmployeeAsync(User, cancellationToken);
        if (employee is null)
        {
            return Forbid();
        }

        Results = await _approvalService.GetApproverRequestsAsync(
            employee.PsNo,
            Status,
            SearchTerm,
            Math.Max(1, PageNumber),
            AppConstants.DefaultPageSize,
            cancellationToken);

        return Page();
    }
}
