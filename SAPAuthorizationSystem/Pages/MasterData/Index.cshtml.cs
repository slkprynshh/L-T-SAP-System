using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SAPAuthorizationSystem.Data;
using SAPAuthorizationSystem.Models;
using SAPAuthorizationSystem.Services.Interfaces;

namespace SAPAuthorizationSystem.Pages.MasterData;

[Authorize(Policy = "AdminOnly")]
public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly IEmployeeService _employeeService;
    private readonly ILogger<IndexModel> _logger;

    public IndexModel(
        ApplicationDbContext context,
        IEmployeeService employeeService,
        ILogger<IndexModel> logger)
    {
        _context = context;
        _employeeService = employeeService;
        _logger = logger;
    }

    [BindProperty(SupportsGet = true)] public string Tab { get; set; } = "companies";
    [BindProperty] public AdminRecordInput Input { get; set; } = new();

    public bool IsTabUnlocked { get; private set; }
    public string ActiveEntityType => Tab?.Trim().ToLowerInvariant() switch
    {
        "modules" => "Module",
        "processes" => "Process",
        "powerusers" => "PowerUser",
        "hods" => "HOD",
        _ => "Company"
    };

    public IReadOnlyList<AdminRecordRow> Records { get; private set; } = Array.Empty<AdminRecordRow>();

    public SelectList CompanyOptions { get; private set; } = new(Array.Empty<SelectListItem>());
    public SelectList ModuleOptions { get; private set; } = new(Array.Empty<SelectListItem>());
    public SelectList ProcessOptions { get; private set; } = new(Array.Empty<SelectListItem>());
    public SelectList DepartmentOptions { get; private set; } = new(Array.Empty<SelectListItem>());
    public SelectList EmployeeOptions { get; private set; } = new(Array.Empty<SelectListItem>());

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var employee = await _employeeService.ResolveAuthenticatedEmployeeAsync(User, cancellationToken);
        if (employee is null)
        {
            return Forbid();
        }

        Tab = NormalizeTab(Tab);

        // Strict tab isolation: if user switched tabs, automatically lock the previous tab's admin state
        var unlockedTab = HttpContext.Session.GetString("ShaktiAdminUnlockedTab");
        if (!string.IsNullOrEmpty(unlockedTab) && !string.Equals(unlockedTab, Tab, StringComparison.OrdinalIgnoreCase))
        {
            HttpContext.Session.Remove("ShaktiAdminUnlockedTab");
            unlockedTab = null;
        }

        IsTabUnlocked = string.Equals(unlockedTab, Tab, StringComparison.OrdinalIgnoreCase);

        await LoadRecordsAsync(cancellationToken);
        if (IsTabUnlocked)
        {
            await LoadAdminDropdownsAsync(cancellationToken);
        }

        return Page();
    }

    public async Task<IActionResult> OnPostSaveRecordAsync(CancellationToken cancellationToken)
    {
        var tab = NormalizeTab(Input.ReturnTab);
        if (!IsTabAuthorized(tab))
        {
            _logger.LogWarning("Unauthorized tab-scoped save attempt for tab {Tab}.", tab);
            return Forbid();
        }

        var entityType = tab switch
        {
            "modules" => "Module",
            "processes" => "Process",
            "powerusers" => "PowerUser",
            "hods" => "HOD",
            _ => "Company"
        };

        try
        {
            switch (entityType)
            {
                case "Company":
                {
                    var code = (Input.Code ?? string.Empty).Trim();
                    var name = (Input.Name ?? string.Empty).Trim();
                    if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                    { TempData["ErrorMessage"] = "Code and Name are required."; break; }

                    if (Input.Id > 0)
                    {
                        var item = await _context.Companies.SingleOrDefaultAsync(c => c.CompanyID == Input.Id, cancellationToken);
                        if (item is null) { TempData["ErrorMessage"] = "Record not found."; break; }
                        item.CompanyCode = code; item.CompanyName = name; item.IsActive = Input.IsActive;
                        await _context.SaveChangesAsync(cancellationToken);
                        TempData["SuccessMessage"] = "Updated successfully.";
                    }
                    else
                    {
                        _context.Companies.Add(new Company { CompanyCode = code, CompanyName = name, IsActive = Input.IsActive });
                        await _context.SaveChangesAsync(cancellationToken);
                        TempData["SuccessMessage"] = "Added successfully.";
                    }
                    break;
                }
                case "Module":
                {
                    var code = (Input.Code ?? string.Empty).Trim();
                    var name = (Input.Name ?? string.Empty).Trim();
                    if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                    { TempData["ErrorMessage"] = "Code and Name are required."; break; }

                    if (Input.Id > 0)
                    {
                        var item = await _context.SAPModules.SingleOrDefaultAsync(m => m.ModuleID == Input.Id, cancellationToken);
                        if (item is null) { TempData["ErrorMessage"] = "Record not found."; break; }
                        item.ModuleCode = code; item.ModuleName = name; item.IsActive = Input.IsActive;
                        await _context.SaveChangesAsync(cancellationToken);
                        TempData["SuccessMessage"] = "Updated successfully.";
                    }
                    else
                    {
                        _context.SAPModules.Add(new SAPModule { ModuleCode = code, ModuleName = name, IsActive = Input.IsActive });
                        await _context.SaveChangesAsync(cancellationToken);
                        TempData["SuccessMessage"] = "Added successfully.";
                    }
                    break;
                }
                case "Process":
                {
                    var code = (Input.Code ?? string.Empty).Trim();
                    var name = (Input.Name ?? string.Empty).Trim();
                    if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name) || !Input.ModuleID.HasValue || Input.ModuleID.Value <= 0)
                    { TempData["ErrorMessage"] = "Code, Name, and SAP Module are required."; break; }

                    if (Input.Id > 0)
                    {
                        var item = await _context.Processes.SingleOrDefaultAsync(p => p.ProcessID == Input.Id, cancellationToken);
                        if (item is null) { TempData["ErrorMessage"] = "Record not found."; break; }
                        item.ProcessCode = code; item.ProcessName = name; item.ModuleID = Input.ModuleID.Value; item.IsActive = Input.IsActive;
                        await _context.SaveChangesAsync(cancellationToken);
                        TempData["SuccessMessage"] = "Updated successfully.";
                    }
                    else
                    {
                        _context.Processes.Add(new Process { ProcessCode = code, ProcessName = name, ModuleID = Input.ModuleID.Value, IsActive = Input.IsActive });
                        await _context.SaveChangesAsync(cancellationToken);
                        TempData["SuccessMessage"] = "Added successfully.";
                    }
                    break;
                }
                case "PowerUser":
                {
                    if (!Input.ProcessID.HasValue || Input.ProcessID.Value <= 0 || string.IsNullOrWhiteSpace(Input.PsNo))
                    { TempData["ErrorMessage"] = "Process and Employee are required."; break; }

                    if (Input.Id > 0)
                    {
                        var item = await _context.PowerUsers.SingleOrDefaultAsync(p => p.PowerUserID == Input.Id, cancellationToken);
                        if (item is null) { TempData["ErrorMessage"] = "Record not found."; break; }
                        item.ProcessID = Input.ProcessID.Value; item.PsNo = Input.PsNo.Trim(); item.IsActive = Input.IsActive;
                        await _context.SaveChangesAsync(cancellationToken);
                        TempData["SuccessMessage"] = "Updated successfully.";
                    }
                    else
                    {
                        _context.PowerUsers.Add(new SAPAuthorizationSystem.Models.PowerUser { ProcessID = Input.ProcessID.Value, PsNo = Input.PsNo.Trim(), IsActive = Input.IsActive });
                        await _context.SaveChangesAsync(cancellationToken);
                        TempData["SuccessMessage"] = "Added successfully.";
                    }
                    break;
                }
                case "HOD":
                {
                    if (!Input.CompanyID.HasValue || Input.CompanyID.Value <= 0 ||
                        !Input.DepartmentID.HasValue || Input.DepartmentID.Value <= 0 ||
                        string.IsNullOrWhiteSpace(Input.PsNo))
                    { TempData["ErrorMessage"] = "Company, Scope, and Employee are required."; break; }

                    if (Input.Id > 0)
                    {
                        var item = await _context.HODAssignments.SingleOrDefaultAsync(h => h.HODAssignmentID == Input.Id, cancellationToken);
                        if (item is null) { TempData["ErrorMessage"] = "Record not found."; break; }
                        item.CompanyID = Input.CompanyID.Value; item.DepartmentID = Input.DepartmentID.Value; item.PsNo = Input.PsNo.Trim(); item.IsActive = Input.IsActive;
                        await _context.SaveChangesAsync(cancellationToken);
                        TempData["SuccessMessage"] = "Updated successfully.";
                    }
                    else
                    {
                        _context.HODAssignments.Add(new HODAssignment
                        {
                            CompanyID = Input.CompanyID.Value,
                            DepartmentID = Input.DepartmentID.Value,
                            PsNo = Input.PsNo.Trim(),
                            IsActive = Input.IsActive
                        });
                        await _context.SaveChangesAsync(cancellationToken);
                        TempData["SuccessMessage"] = "Added successfully.";
                    }
                    break;
                }
            }
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error saving master record ({EntityType}).", entityType);
            TempData["ErrorMessage"] = "Unable to save record. Please check for duplicate codes or conflicting active assignments.";
        }

        return RedirectToPage(new { Tab = tab });
    }

    public async Task<IActionResult> OnPostDeleteRecordAsync(string returnTab, int id, CancellationToken cancellationToken)
    {
        var tab = NormalizeTab(returnTab);
        if (!IsTabAuthorized(tab))
        {
            _logger.LogWarning("Unauthorized tab-scoped delete attempt for tab {Tab}.", tab);
            return Forbid();
        }

        try
        {
            switch (tab)
            {
                case "modules":
                    var m = await _context.SAPModules.SingleOrDefaultAsync(x => x.ModuleID == id, cancellationToken);
                    if (m is not null) { m.IsActive = false; await _context.SaveChangesAsync(cancellationToken); }
                    break;
                case "processes":
                    var p = await _context.Processes.SingleOrDefaultAsync(x => x.ProcessID == id, cancellationToken);
                    if (p is not null) { p.IsActive = false; await _context.SaveChangesAsync(cancellationToken); }
                    break;
                case "powerusers":
                    var pu = await _context.PowerUsers.SingleOrDefaultAsync(x => x.PowerUserID == id, cancellationToken);
                    if (pu is not null) { pu.IsActive = false; await _context.SaveChangesAsync(cancellationToken); }
                    break;
                case "hods":
                    var h = await _context.HODAssignments.SingleOrDefaultAsync(x => x.HODAssignmentID == id, cancellationToken);
                    if (h is not null) { h.IsActive = false; await _context.SaveChangesAsync(cancellationToken); }
                    break;
                default:
                    var c = await _context.Companies.SingleOrDefaultAsync(x => x.CompanyID == id, cancellationToken);
                    if (c is not null) { c.IsActive = false; await _context.SaveChangesAsync(cancellationToken); }
                    break;
            }

            TempData["SuccessMessage"] = "Record deactivated and preserved in the database. Click Restore anytime to retrieve it.";
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Unable to deactivate master record ({Tab}, ID {Id}).", tab, id);
            TempData["ErrorMessage"] = "Unable to deactivate this item. Please try again.";
        }

        return RedirectToPage(new { Tab = tab });
    }

    public async Task<IActionResult> OnPostRestoreRecordAsync(string returnTab, int id, CancellationToken cancellationToken)
    {
        var tab = NormalizeTab(returnTab);
        if (!IsTabAuthorized(tab))
        {
            _logger.LogWarning("Unauthorized tab-scoped restore attempt for tab {Tab}.", tab);
            return Forbid();
        }

        try
        {
            switch (tab)
            {
                case "modules":
                    var m = await _context.SAPModules.SingleOrDefaultAsync(x => x.ModuleID == id, cancellationToken);
                    if (m is not null) { m.IsActive = true; await _context.SaveChangesAsync(cancellationToken); }
                    break;
                case "processes":
                    var p = await _context.Processes.SingleOrDefaultAsync(x => x.ProcessID == id, cancellationToken);
                    if (p is not null) { p.IsActive = true; await _context.SaveChangesAsync(cancellationToken); }
                    break;
                case "powerusers":
                    var pu = await _context.PowerUsers.SingleOrDefaultAsync(x => x.PowerUserID == id, cancellationToken);
                    if (pu is not null) { pu.IsActive = true; await _context.SaveChangesAsync(cancellationToken); }
                    break;
                case "hods":
                    var h = await _context.HODAssignments.SingleOrDefaultAsync(x => x.HODAssignmentID == id, cancellationToken);
                    if (h is not null) { h.IsActive = true; await _context.SaveChangesAsync(cancellationToken); }
                    break;
                default:
                    var c = await _context.Companies.SingleOrDefaultAsync(x => x.CompanyID == id, cancellationToken);
                    if (c is not null) { c.IsActive = true; await _context.SaveChangesAsync(cancellationToken); }
                    break;
            }

            TempData["SuccessMessage"] = "Record restored and marked Active.";
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Unable to restore master record ({Tab}, ID {Id}).", tab, id);
            TempData["ErrorMessage"] = "Unable to restore this item because another active assignment already exists.";
        }

        return RedirectToPage(new { Tab = tab });
    }

    public IActionResult OnPostLockTab(string returnTab)
    {
        HttpContext.Session.Remove("ShaktiAdminUnlockedTab");
        return RedirectToPage(new { Tab = NormalizeTab(returnTab) });
    }

    private bool IsTabAuthorized(string tab) =>
        string.Equals(HttpContext.Session.GetString("ShaktiAdminUnlockedTab"), tab, StringComparison.OrdinalIgnoreCase);

    private async Task LoadRecordsAsync(CancellationToken cancellationToken)
    {
        Records = Tab switch
        {
            "modules" => await _context.SAPModules.AsNoTracking().OrderBy(m => m.ModuleCode)
                .Select(m => new AdminRecordRow(m.ModuleID, m.ModuleCode, m.ModuleName, "", null, null, null, "", m.IsActive)).ToListAsync(cancellationToken),
            "processes" => await _context.Processes.AsNoTracking().OrderBy(p => p.Module!.ModuleCode).ThenBy(p => p.ProcessCode)
                .Select(p => new AdminRecordRow(p.ProcessID, p.ProcessCode, p.ProcessName, p.Module!.ModuleCode, p.ModuleID, null, null, "", p.IsActive)).ToListAsync(cancellationToken),
            "powerusers" => await _context.PowerUsers.AsNoTracking().OrderBy(pu => pu.Process!.Module!.ModuleCode).ThenBy(pu => pu.Process!.ProcessName)
                .Select(pu => new AdminRecordRow(pu.PowerUserID, pu.Process!.Module!.ModuleCode + " / " + pu.Process.ProcessName, pu.Employee!.Name, pu.PsNo, null, pu.ProcessID, null, pu.PsNo, pu.IsActive)).ToListAsync(cancellationToken),
            "hods" => await _context.HODAssignments.AsNoTracking().OrderBy(h => h.Company!.CompanyName)
                .Select(h => new AdminRecordRow(h.HODAssignmentID, h.Company!.CompanyName, h.Employee!.Name + " (" + h.PsNo + ")", h.Department!.DepartmentName, h.CompanyID, null, h.DepartmentID, h.PsNo, h.IsActive)).ToListAsync(cancellationToken),
            _ => await _context.Companies.AsNoTracking().OrderBy(c => c.CompanyCode)
                .Select(c => new AdminRecordRow(c.CompanyID, c.CompanyCode, c.CompanyName, "", null, null, null, "", c.IsActive)).ToListAsync(cancellationToken)
        };
    }

    private async Task LoadAdminDropdownsAsync(CancellationToken cancellationToken)
    {
        var companies = await _context.Companies.AsNoTracking().OrderBy(c => c.CompanyName)
            .Select(c => new { c.CompanyID, Label = c.CompanyCode + " - " + c.CompanyName }).ToListAsync(cancellationToken);
        var modules = await _context.SAPModules.AsNoTracking().OrderBy(m => m.ModuleCode)
            .Select(m => new { m.ModuleID, Label = m.ModuleCode + " - " + m.ModuleName }).ToListAsync(cancellationToken);
        var processes = await _context.Processes.AsNoTracking().OrderBy(p => p.Module!.ModuleCode).ThenBy(p => p.ProcessName)
            .Select(p => new { p.ProcessID, Label = p.Module!.ModuleCode + " - " + p.ProcessName }).ToListAsync(cancellationToken);
        var departments = await _context.Departments.AsNoTracking().OrderBy(d => d.DepartmentName)
            .Select(d => new { d.DepartmentID, d.DepartmentName }).ToListAsync(cancellationToken);
        var employees = await _context.Employees.AsNoTracking().Where(e => e.IsActive).OrderBy(e => e.Name)
            .Select(e => new { e.PsNo, Label = e.Name + " (" + e.PsNo + ")" }).ToListAsync(cancellationToken);

        CompanyOptions = new SelectList(companies, "CompanyID", "Label");
        ModuleOptions = new SelectList(modules, "ModuleID", "Label");
        ProcessOptions = new SelectList(processes, "ProcessID", "Label");
        DepartmentOptions = new SelectList(departments, "DepartmentID", "DepartmentName");
        EmployeeOptions = new SelectList(employees, "PsNo", "Label");
    }

    private static string NormalizeTab(string? tab) => tab?.Trim().ToLowerInvariant() switch
    {
        "modules" => "modules",
        "processes" => "processes",
        "powerusers" => "powerusers",
        "hods" => "hods",
        _ => "companies"
    };

    public class AdminRecordInput
    {
        public string ReturnTab { get; set; } = "companies";
        public int Id { get; set; }
        public string? Code { get; set; }
        public string? Name { get; set; }
        public int? ModuleID { get; set; }
        public int? ProcessID { get; set; }
        public int? CompanyID { get; set; }
        public int? DepartmentID { get; set; }
        public string? PsNo { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public record AdminRecordRow(int Id, string Col1, string Col2, string Col3, int? Ref1Id, int? Ref2Id, int? Ref3Id, string PsNo, bool IsActive);
}
