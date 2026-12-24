using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using SAPAuthorizationSystem.Constants;
using SAPAuthorizationSystem.Services.Interfaces;
using SAPAuthorizationSystem.ViewModels;

namespace SAPAuthorizationSystem.Pages.SAPAuthorization;

[Authorize]
public class CreateModel : PageModel
{
    private readonly IRequestService _requestService;
    private readonly IMasterDataService _masterDataService;
    private readonly IEmployeeService _employeeService;
    private readonly ILogger<CreateModel> _logger;

    public CreateModel(
        IRequestService requestService,
        IMasterDataService masterDataService,
        IEmployeeService employeeService,
        ILogger<CreateModel> logger)
    {
        _requestService = requestService;
        _masterDataService = masterDataService;
        _employeeService = employeeService;
        _logger = logger;
    }

    [BindProperty]
    public SAPAuthorizationRequestInputModel Input { get; set; } = new();

    public EmployeeProfileViewModel? CurrentEmployee { get; private set; }
    public ApproverViewModel? AssignedPowerUser { get; private set; }
    public ApproverViewModel? AssignedHOD { get; private set; }
    public string? PowerUserError { get; private set; }
    public string? HODError { get; private set; }

    public SelectList RequestTypes { get; private set; } = new(Array.Empty<SelectListItem>());
    public SelectList Companies { get; private set; } = new(Array.Empty<SelectListItem>());
    public SelectList Units { get; private set; } = new(Array.Empty<SelectListItem>());
    public SelectList SAPModules { get; private set; } = new(Array.Empty<SelectListItem>());
    public SelectList Processes { get; private set; } = new(Array.Empty<SelectListItem>());
    public SelectList Currencies { get; private set; } = new(Array.Empty<SelectListItem>());

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        CurrentEmployee = await _employeeService.ResolveAuthenticatedEmployeeAsync(User, cancellationToken);
        if (CurrentEmployee is null)
        {
            return Forbid();
        }

        // Server-issued idempotency token for duplicate submission protection
        Input.IdempotencyKey = Guid.NewGuid().ToString("N");

        await LoadDropdownsAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnGetUnitsAsync(int companyId, CancellationToken cancellationToken)
    {
        if (companyId <= 0)
        {
            return BadRequest(new { message = "Please select a valid company." });
        }

        var units = await _masterDataService.GetUnitsByCompanyAsync(companyId, cancellationToken);
        return new JsonResult(units);
    }

    public async Task<IActionResult> OnGetProcessesAsync(int moduleId, CancellationToken cancellationToken)
    {
        if (moduleId <= 0)
        {
            return BadRequest(new { message = "Please select a valid SAP module." });
        }

        var processes = await _masterDataService.GetProcessesByModuleAsync(moduleId, cancellationToken);
        return new JsonResult(processes);
    }

    public async Task<IActionResult> OnGetPowerUserAsync(int processId, CancellationToken cancellationToken)
    {
        if (processId <= 0)
        {
            return BadRequest(new { message = "Please select a valid process." });
        }

        var result = await _masterDataService.GetPowerUserByProcessAsync(processId, cancellationToken);
        if (!result.Success || result.Approver is null)
        {
            return NotFound(new { message = result.ErrorMessage ?? "No active Power User is configured for the selected process." });
        }

        return new JsonResult(result.Approver);
    }

    public async Task<IActionResult> OnGetHODAsync(int companyId, int unitId, CancellationToken cancellationToken)
    {
        if (companyId <= 0 || unitId <= 0)
        {
            return BadRequest(new { message = "Please select a valid company and unit." });
        }

        var employee = await _employeeService.ResolveAuthenticatedEmployeeAsync(User, cancellationToken);
        if (employee is null)
        {
            return Forbid();
        }

        // DepartmentID is ALWAYS read from the trusted server-side employee profile
        var result = await _masterDataService.GetHODByOrganizationAsync(companyId, unitId, employee.DepartmentID, cancellationToken);
        if (!result.Success || result.Approver is null)
        {
            return NotFound(new { message = result.ErrorMessage ?? "No active HOD is configured for the selected organization." });
        }

        return new JsonResult(result.Approver);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        CurrentEmployee = await _employeeService.ResolveAuthenticatedEmployeeAsync(User, cancellationToken);
        if (CurrentEmployee is null)
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(Input.IdempotencyKey))
        {
            Input.IdempotencyKey = Guid.NewGuid().ToString("N");
        }

        if (!ModelState.IsValid)
        {
            if (Input.Attachment is not null)
            {
                ViewData["AttachmentReselectNotice"] =
                    "For browser security reasons, please re-select your supporting attachment before resubmitting.";
            }

            await LoadDropdownsAsync(cancellationToken);
            await LoadApproverPreviewsAsync(cancellationToken);
            return Page();
        }

        var result = await _requestService.SubmitRequestAsync(Input, CurrentEmployee, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(result.ErrorField ?? string.Empty, result.ErrorMessage ?? "Unable to submit the request. Please try again.");
            if (Input.Attachment is not null)
            {
                ViewData["AttachmentReselectNotice"] =
                    "For browser security reasons, please re-select your supporting attachment before resubmitting.";
            }

            await LoadDropdownsAsync(cancellationToken);
            await LoadApproverPreviewsAsync(cancellationToken);
            return Page();
        }

        TempData["SuccessMessage"] = $"SAP Authorization Request #{result.Data} has been submitted successfully.";
        if (!string.IsNullOrWhiteSpace(result.WarningMessage))
        {
            TempData["WarningMessage"] = result.WarningMessage;
        }

        _logger.LogInformation("Redirecting PsNo {PsNo} to Details page for RequestID {RequestId}.", CurrentEmployee.PsNo, result.Data);
        return RedirectToPage("/SAPAuthorization/Details", new { id = result.Data });
    }

    private async Task LoadDropdownsAsync(CancellationToken cancellationToken)
    {
        var requestTypes = await _masterDataService.GetActiveRequestTypesAsync(cancellationToken);
        var companies = await _masterDataService.GetActiveCompaniesAsync(cancellationToken);
        var modules = await _masterDataService.GetActiveModulesAsync(cancellationToken);

        RequestTypes = new SelectList(requestTypes, nameof(DropdownItemViewModel.Id), nameof(DropdownItemViewModel.Name), Input.RequestTypeID);
        Companies = new SelectList(companies, nameof(DropdownItemViewModel.Id), nameof(DropdownItemViewModel.Name), Input.CompanyID);
        SAPModules = new SelectList(modules, nameof(DropdownItemViewModel.Id), nameof(DropdownItemViewModel.Name), Input.ModuleID);

        var units = Input.CompanyID.HasValue && Input.CompanyID.Value > 0
            ? await _masterDataService.GetUnitsByCompanyAsync(Input.CompanyID.Value, cancellationToken)
            : Array.Empty<DropdownItemViewModel>();
        Units = new SelectList(units, nameof(DropdownItemViewModel.Id), nameof(DropdownItemViewModel.Name), Input.UnitID);

        var processes = Input.ModuleID.HasValue && Input.ModuleID.Value > 0
            ? await _masterDataService.GetProcessesByModuleAsync(Input.ModuleID.Value, cancellationToken)
            : Array.Empty<DropdownItemViewModel>();
        Processes = new SelectList(processes, nameof(DropdownItemViewModel.Id), nameof(DropdownItemViewModel.Name), Input.ProcessID);

        var currencyItems = AppConstants.ValidCurrencies.Select(c => new SelectListItem(c, c)).ToList();
        Currencies = new SelectList(currencyItems, nameof(SelectListItem.Value), nameof(SelectListItem.Text), Input.Currency ?? "All");
    }

    private async Task LoadApproverPreviewsAsync(CancellationToken cancellationToken)
    {
        if (Input.ProcessID.HasValue && Input.ProcessID.Value > 0)
        {
            var pu = await _masterDataService.GetPowerUserByProcessAsync(Input.ProcessID.Value, cancellationToken);
            if (pu.Success) AssignedPowerUser = pu.Approver;
            else PowerUserError = pu.ErrorMessage;
        }

        if (CurrentEmployee is not null && Input.CompanyID.HasValue && Input.CompanyID.Value > 0 && Input.UnitID.HasValue && Input.UnitID.Value > 0)
        {
            var hod = await _masterDataService.GetHODByOrganizationAsync(Input.CompanyID.Value, Input.UnitID.Value, CurrentEmployee.DepartmentID, cancellationToken);
            if (hod.Success) AssignedHOD = hod.Approver;
            else HODError = hod.ErrorMessage;
        }
    }
}
