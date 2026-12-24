using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SAPAuthorizationSystem.Data;
using SAPAuthorizationSystem.Services.Interfaces;
using SAPAuthorizationSystem.ViewModels;

namespace SAPAuthorizationSystem.Services;

public class MasterDataService : IMasterDataService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<MasterDataService> _logger;

    public MasterDataService(ApplicationDbContext context, ILogger<MasterDataService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IReadOnlyList<DropdownItemViewModel>> GetActiveRequestTypesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.RequestTypes
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.RequestTypeID)
            .Select(x => new DropdownItemViewModel
            {
                Id = x.RequestTypeID,
                Code = x.RequestTypeCode,
                Name = x.RequestTypeName
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DropdownItemViewModel>> GetActiveCompaniesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Companies
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.CompanyName)
            .Select(x => new DropdownItemViewModel
            {
                Id = x.CompanyID,
                Code = x.CompanyCode,
                Name = x.CompanyName
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DropdownItemViewModel>> GetUnitsByCompanyAsync(int companyId, CancellationToken cancellationToken = default)
    {
        if (companyId <= 0)
        {
            return Array.Empty<DropdownItemViewModel>();
        }

        return await _context.Units
            .AsNoTracking()
            .Where(x => x.CompanyID == companyId && x.IsActive && x.Company!.IsActive)
            .OrderBy(x => x.UnitName)
            .Select(x => new DropdownItemViewModel
            {
                Id = x.UnitID,
                Code = x.UnitCode,
                Name = x.UnitName
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DropdownItemViewModel>> GetActiveModulesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SAPModules
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.ModuleCode)
            .Select(x => new DropdownItemViewModel
            {
                Id = x.ModuleID,
                Code = x.ModuleCode,
                Name = $"{x.ModuleCode} - {x.ModuleName}"
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DropdownItemViewModel>> GetProcessesByModuleAsync(int moduleId, CancellationToken cancellationToken = default)
    {
        if (moduleId <= 0)
        {
            return Array.Empty<DropdownItemViewModel>();
        }

        return await _context.Processes
            .AsNoTracking()
            .Where(x => x.ModuleID == moduleId && x.IsActive && x.Module!.IsActive)
            .OrderBy(x => x.ProcessName)
            .Select(x => new DropdownItemViewModel
            {
                Id = x.ProcessID,
                Code = x.ProcessCode,
                Name = x.ProcessName
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DropdownItemViewModel>> GetActiveDepartmentsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Departments
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.DepartmentName)
            .Select(x => new DropdownItemViewModel
            {
                Id = x.DepartmentID,
                Code = x.DepartmentCode,
                Name = x.DepartmentName
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<ApproverResult> GetPowerUserByProcessAsync(int processId, CancellationToken cancellationToken = default)
    {
        if (processId <= 0)
        {
            return new ApproverResult(false, null, "Please select a valid process.");
        }

        var matches = await (
            from assignment in _context.PowerUsers.AsNoTracking()
            join employee in _context.Employees.AsNoTracking()
                on assignment.PsNo equals employee.PsNo
            join process in _context.Processes.AsNoTracking()
                on assignment.ProcessID equals process.ProcessID
            where assignment.ProcessID == processId
                  && process.IsActive
                  && assignment.IsActive
                  && employee.IsActive
            select new ApproverViewModel
            {
                PsNo = employee.PsNo,
                Name = employee.Name
            }
        ).Take(2).ToListAsync(cancellationToken);

        if (matches.Count == 0)
        {
            _logger.LogWarning("No active Power User configured for ProcessID {ProcessId}", processId);
            return new ApproverResult(false, null, "No active Power User is configured for the selected process.");
        }

        if (matches.Count > 1)
        {
            _logger.LogError("Conflicting active Power User assignments detected for ProcessID {ProcessId}", processId);
            return new ApproverResult(false, null, "Configuration error: Multiple active Power Users are configured for the selected process.");
        }

        return new ApproverResult(true, matches[0], null);
    }

    public async Task<ApproverResult> GetHODByOrganizationAsync(
        int companyId,
        int unitId,
        int departmentId,
        CancellationToken cancellationToken = default)
    {
        if (companyId <= 0 || unitId <= 0 || departmentId <= 0)
        {
            return new ApproverResult(false, null, "Please select a valid company and unit.");
        }

        var unitBelongsToCompany = await _context.Units
            .AsNoTracking()
            .AnyAsync(u => u.UnitID == unitId && u.CompanyID == companyId && u.IsActive, cancellationToken);

        if (!unitBelongsToCompany)
        {
            return new ApproverResult(false, null, "The selected unit does not belong to the selected company.");
        }

        var matches = await (
            from assignment in _context.HODAssignments.AsNoTracking()
            join employee in _context.Employees.AsNoTracking()
                on assignment.PsNo equals employee.PsNo
            where assignment.CompanyID == companyId
                  && assignment.UnitID == unitId
                  && assignment.DepartmentID == departmentId
                  && assignment.IsActive
                  && employee.IsActive
            select new ApproverViewModel
            {
                PsNo = employee.PsNo,
                Name = employee.Name
            }
        ).Take(2).ToListAsync(cancellationToken);

        if (matches.Count == 0)
        {
            _logger.LogWarning(
                "No active HOD configured for CompanyID {CompanyId}, UnitID {UnitId}, DepartmentID {DepartmentId}",
                companyId, unitId, departmentId);
            return new ApproverResult(false, null, "No active HOD is configured for the selected organization.");
        }

        if (matches.Count > 1)
        {
            _logger.LogError(
                "Conflicting active HOD assignments detected for CompanyID {CompanyId}, UnitID {UnitId}, DepartmentID {DepartmentId}",
                companyId, unitId, departmentId);
            return new ApproverResult(false, null, "Configuration error: Multiple active HODs are configured for the selected organization.");
        }

        return new ApproverResult(true, matches[0], null);
    }
}
