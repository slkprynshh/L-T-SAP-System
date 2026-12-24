using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SAPAuthorizationSystem.Services.Interfaces;
using SAPAuthorizationSystem.ViewModels;

namespace SAPAuthorizationSystem.Pages.Approvals;

[Authorize]
public class ReviewModel : PageModel
{
    private readonly IRequestService _requestService;
    private readonly IApprovalService _approvalService;
    private readonly IEmployeeService _employeeService;

    public ReviewModel(
        IRequestService requestService,
        IApprovalService approvalService,
        IEmployeeService employeeService)
    {
        _requestService = requestService;
        _approvalService = approvalService;
        _employeeService = employeeService;
    }

    public RequestDetailsViewModel? Details { get; private set; }

    [BindProperty]
    public ApprovalInputModel ApprovalInput { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var employee = await _employeeService.ResolveAuthenticatedEmployeeAsync(User, cancellationToken);
        if (employee is null)
        {
            return Forbid();
        }

        Details = await _requestService.GetAuthorizedRequestDetailsAsync(id, employee, cancellationToken);
        if (Details is null)
        {
            return NotFound();
        }

        ApprovalInput.RequestID = id;
        return Page();
    }

    public async Task<IActionResult> OnPostApproveAsync(CancellationToken cancellationToken)
    {
        var employee = await _employeeService.ResolveAuthenticatedEmployeeAsync(User, cancellationToken);
        if (employee is null)
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            Details = await _requestService.GetAuthorizedRequestDetailsAsync(ApprovalInput.RequestID, employee, cancellationToken);
            if (Details is null) return NotFound();
            return Page();
        }

        var result = await _approvalService.ApproveAsync(
            ApprovalInput.RequestID,
            employee,
            ApprovalInput.Comments,
            cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(result.ErrorField ?? string.Empty, result.ErrorMessage ?? "Unable to approve request.");
            Details = await _requestService.GetAuthorizedRequestDetailsAsync(ApprovalInput.RequestID, employee, cancellationToken);
            if (Details is null) return NotFound();
            return Page();
        }

        TempData["SuccessMessage"] = $"Request #{ApprovalInput.RequestID} has been approved.";
        if (!string.IsNullOrWhiteSpace(result.WarningMessage))
        {
            TempData["WarningMessage"] = result.WarningMessage;
        }

        return RedirectToPage("/SAPAuthorization/Details", new { id = ApprovalInput.RequestID });
    }

    public async Task<IActionResult> OnPostRejectAsync(CancellationToken cancellationToken)
    {
        var employee = await _employeeService.ResolveAuthenticatedEmployeeAsync(User, cancellationToken);
        if (employee is null)
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            Details = await _requestService.GetAuthorizedRequestDetailsAsync(ApprovalInput.RequestID, employee, cancellationToken);
            if (Details is null) return NotFound();
            return Page();
        }

        var result = await _approvalService.RejectAsync(
            ApprovalInput.RequestID,
            employee,
            ApprovalInput.Comments,
            cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(result.ErrorField ?? string.Empty, result.ErrorMessage ?? "Unable to reject request.");
            Details = await _requestService.GetAuthorizedRequestDetailsAsync(ApprovalInput.RequestID, employee, cancellationToken);
            if (Details is null) return NotFound();
            return Page();
        }

        TempData["SuccessMessage"] = $"Request #{ApprovalInput.RequestID} has been rejected.";
        if (!string.IsNullOrWhiteSpace(result.WarningMessage))
        {
            TempData["WarningMessage"] = result.WarningMessage;
        }

        return RedirectToPage("/SAPAuthorization/Details", new { id = ApprovalInput.RequestID });
    }
}
