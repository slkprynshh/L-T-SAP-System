using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SAPAuthorizationSystem.Services.Interfaces;
using SAPAuthorizationSystem.ViewModels;

namespace SAPAuthorizationSystem.Pages.SAPAuthorization;

[Authorize]
public class DetailsModel : PageModel
{
    private readonly IRequestService _requestService;
    private readonly IEmployeeService _employeeService;
    private readonly IAttachmentService _attachmentService;

    public DetailsModel(
        IRequestService requestService,
        IEmployeeService employeeService,
        IAttachmentService attachmentService)
    {
        _requestService = requestService;
        _employeeService = employeeService;
        _attachmentService = attachmentService;
    }

    public RequestDetailsViewModel? Details { get; private set; }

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

        return Page();
    }

    public async Task<IActionResult> OnGetDownloadAttachmentAsync(int attachmentId, CancellationToken cancellationToken)
    {
        var employee = await _employeeService.ResolveAuthenticatedEmployeeAsync(User, cancellationToken);
        if (employee is null)
        {
            return Forbid();
        }

        var result = await _attachmentService.OpenAuthorizedAttachmentAsync(
            attachmentId,
            employee.PsNo,
            employee.IsAdmin,
            cancellationToken);

        if (result is null)
        {
            return Forbid();
        }

        return File(result.FileStream, result.ContentType, result.OriginalFileName);
    }
}
