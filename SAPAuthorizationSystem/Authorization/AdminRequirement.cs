using Microsoft.AspNetCore.Authorization;
using SAPAuthorizationSystem.Services.Interfaces;

namespace SAPAuthorizationSystem.Authorization;

public class AdminRequirement : IAuthorizationRequirement
{
}

public class AdminAuthorizationHandler : AuthorizationHandler<AdminRequirement>
{
    private readonly IEmployeeService _employeeService;
    private readonly IConfiguration _configuration;

    public AdminAuthorizationHandler(
        IEmployeeService employeeService,
        IConfiguration configuration)
    {
        _employeeService = employeeService;
        _configuration = configuration;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        AdminRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            return;
        }

        // 1. Server-side Shakti Admin Modal session flag
        if (context.Resource is HttpContext httpContext &&
            string.Equals(httpContext.Session.GetString("ShaktiAdminAuthenticated"), "true", StringComparison.Ordinal))
        {
            context.Succeed(requirement);
            return;
        }

        // 2. Optional enterprise AD / Entra ID security group check (configured in appsettings.json)
        var adminGroup = _configuration["Authorization:AdminGroup"];
        if (!string.IsNullOrWhiteSpace(adminGroup) && context.User.IsInRole(adminGroup))
        {
            context.Succeed(requirement);
            return;
        }

        // 3. Database-driven Employee.IsAdmin check
        var employee = await _employeeService.ResolveAuthenticatedEmployeeAsync(context.User);
        if (employee?.IsAdmin == true)
        {
            context.Succeed(requirement);
        }
    }
}
