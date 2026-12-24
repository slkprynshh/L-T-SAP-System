using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SAPAuthorizationSystem.Data;
using SAPAuthorizationSystem.Services.Interfaces;

namespace SAPAuthorizationSystem.Pages.MasterData;

[Authorize]
public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly IEmployeeService _employeeService;

    public IndexModel(ApplicationDbContext context, IEmployeeService employeeService)
    {
        _context = context;
        _employeeService = employeeService;
    }

    [BindProperty(SupportsGet = true)]
    public string Tab { get; set; } = "companies";

    public IReadOnlyList<CompanyUnitRow> CompanyUnits { get; private set; } = Array.Empty<CompanyUnitRow>();
    public IReadOnlyList<ModuleProcessRow> ModuleProcesses { get; private set; } = Array.Empty<ModuleProcessRow>();
    public IReadOnlyList<PowerUserRow> PowerUserRows { get; private set; } = Array.Empty<PowerUserRow>();
    public IReadOnlyList<HODRow> HODRows { get; private set; } = Array.Empty<HODRow>();

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var employee = await _employeeService.ResolveAuthenticatedEmployeeAsync(User, cancellationToken);
        if (employee is null || !employee.IsAdmin)
        {
            return Forbid();
        }

        switch (Tab?.ToLowerInvariant())
        {
            case "modules":
                ModuleProcesses = await _context.Processes
                    .AsNoTracking()
                    .OrderBy(p => p.Module!.ModuleCode)
                    .ThenBy(p => p.ProcessName)
                    .Select(p => new ModuleProcessRow(p.Module!.ModuleCode, p.Module.ModuleName, p.ProcessCode, p.ProcessName, p.IsActive))
                    .ToListAsync(cancellationToken);
                break;

            case "powerusers":
                PowerUserRows = await _context.PowerUsers
                    .AsNoTracking()
                    .OrderBy(pu => pu.Process!.Module!.ModuleCode)
                    .ThenBy(pu => pu.Process!.ProcessName)
                    .Select(pu => new PowerUserRow(pu.Process!.Module!.ModuleCode, pu.Process.ProcessName, pu.Employee!.Name, pu.PsNo, pu.IsActive))
                    .ToListAsync(cancellationToken);
                break;

            case "hods":
                HODRows = await _context.HODAssignments
                    .AsNoTracking()
                    .OrderBy(h => h.Company!.CompanyName)
                    .ThenBy(h => h.Unit!.UnitName)
                    .ThenBy(h => h.Department!.DepartmentName)
                    .Select(h => new HODRow(h.Company!.CompanyName, h.Unit!.UnitName, h.Department!.DepartmentName, h.Employee!.Name, h.PsNo, h.IsActive))
                    .ToListAsync(cancellationToken);
                break;

            default:
                Tab = "companies";
                CompanyUnits = await _context.Units
                    .AsNoTracking()
                    .OrderBy(u => u.Company!.CompanyName)
                    .ThenBy(u => u.UnitName)
                    .Select(u => new CompanyUnitRow(u.Company!.CompanyCode, u.Company.CompanyName, u.UnitCode, u.UnitName, u.IsActive))
                    .ToListAsync(cancellationToken);
                break;
        }

        return Page();
    }

    public record CompanyUnitRow(string CompanyCode, string CompanyName, string UnitCode, string UnitName, bool IsActive);
    public record ModuleProcessRow(string ModuleCode, string ModuleName, string ProcessCode, string ProcessName, bool IsActive);
    public record PowerUserRow(string ModuleCode, string ProcessName, string EmployeeName, string PsNo, bool IsActive);
    public record HODRow(string CompanyName, string UnitName, string DepartmentName, string EmployeeName, string PsNo, bool IsActive);
}
