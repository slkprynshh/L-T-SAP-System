using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SAPAuthorizationSystem.Services.Interfaces;
using SAPAuthorizationSystem.ViewModels;

namespace SAPAuthorizationSystem.Pages.Reports;

[Authorize]
public class IndexModel : PageModel
{
    private readonly IRequestService _requestService;
    private readonly IEmployeeService _employeeService;

    public IndexModel(IRequestService requestService, IEmployeeService employeeService)
    {
        _requestService = requestService;
        _employeeService = employeeService;
    }

    public ReportsSummaryViewModel Summary { get; private set; } = new();
    public bool IsAdminView { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var employee = await _employeeService.ResolveAuthenticatedEmployeeAsync(User, cancellationToken);
        if (employee is null)
        {
            return Forbid();
        }

        IsAdminView = employee.IsAdmin;
        Summary = await _requestService.GetReportsSummaryAsync(employee, cancellationToken);
        return Page();
    }
}
