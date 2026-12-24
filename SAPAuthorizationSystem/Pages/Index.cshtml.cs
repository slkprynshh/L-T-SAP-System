using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SAPAuthorizationSystem.Services.Interfaces;
using SAPAuthorizationSystem.ViewModels;

namespace SAPAuthorizationSystem.Pages;

[Authorize]
public class IndexModel : PageModel
{
    private readonly IEmployeeService _employeeService;
    private readonly IRequestService _requestService;

    public IndexModel(IEmployeeService employeeService, IRequestService requestService)
    {
        _employeeService = employeeService;
        _requestService = requestService;
    }

    public EmployeeProfileViewModel? CurrentEmployee { get; private set; }
    public ReportsSummaryViewModel Summary { get; private set; } = new();
    public int PendingApprovalsCount { get; private set; }
    public IReadOnlyList<RequestStatusViewModel> RecentRequests { get; private set; } = Array.Empty<RequestStatusViewModel>();

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        CurrentEmployee = await _employeeService.ResolveAuthenticatedEmployeeAsync(User, cancellationToken);
        if (CurrentEmployee is null)
        {
            return;
        }

        Summary = await _requestService.GetReportsSummaryAsync(CurrentEmployee, cancellationToken);
        PendingApprovalsCount = await _employeeService.GetPendingApprovalCountAsync(CurrentEmployee.PsNo, cancellationToken);

        var recent = await _requestService.GetEmployeeRequestsAsync(
            CurrentEmployee.PsNo,
            new RequestQueryFilter { PageNumber = 1, PageSize = 5 },
            cancellationToken);
        RecentRequests = recent.Items;
    }
}
