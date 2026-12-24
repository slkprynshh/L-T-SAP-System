using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SAPAuthorizationSystem.Constants;
using SAPAuthorizationSystem.Services.Interfaces;
using SAPAuthorizationSystem.ViewModels;

namespace SAPAuthorizationSystem.Pages.SAPAuthorization;

[Authorize]
public class MyRequestsModel : PageModel
{
    private readonly IRequestService _requestService;
    private readonly IEmployeeService _employeeService;

    public MyRequestsModel(IRequestService requestService, IEmployeeService employeeService)
    {
        _requestService = requestService;
        _employeeService = employeeService;
    }

    [BindProperty(SupportsGet = true)]
    public string? SearchTerm { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Status { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateTime? FromDate { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateTime? ToDate { get; set; }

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

        Results = await _requestService.GetEmployeeRequestsAsync(
            employee.PsNo,
            new RequestQueryFilter
            {
                SearchTerm = SearchTerm,
                Status = Status,
                FromDate = FromDate,
                ToDate = ToDate,
                PageNumber = Math.Max(1, PageNumber),
                PageSize = AppConstants.DefaultPageSize
            },
            cancellationToken);

        return Page();
    }
}
