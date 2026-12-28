#if DEBUG
using System.Net;
using System.Security.Claims;

namespace SAPAuthorizationSystem.Middleware;

/// <summary>
/// DEV-ONLY middleware for repeatable local multi-user RBAC testing WITHOUT
/// changing production Windows Authentication.
///
/// Strictly disabled unless ALL conditions are true:
///   1. Compiled in DEBUG configuration (#if DEBUG)
///   2. ASPNETCORE_ENVIRONMENT == "Development"
///   3. Request originates from loopback (localhost / 127.0.0.1 / ::1)
/// </summary>
public sealed class DevTestIdentityMiddleware
{
    public const string TestPsNoHeader = "X-Dev-Test-PsNo";
    public const string TestPsNoCookie = "Shakti_Dev_PsNo";
    public const string TestRoleCookie = "Shakti_Dev_Role";

    private readonly RequestDelegate _next;
    private readonly IWebHostEnvironment _env;

    public DevTestIdentityMiddleware(RequestDelegate next, IWebHostEnvironment env)
    {
        _next = next;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (_env.IsDevelopment() &&
            context.Connection.RemoteIpAddress is { } remoteIp &&
            IPAddress.IsLoopback(remoteIp))
        {
            string? overridePsNo = null;

            if (context.Request.Cookies.TryGetValue(TestPsNoCookie, out var cookieVal) &&
                !string.IsNullOrWhiteSpace(cookieVal))
            {
                overridePsNo = cookieVal.Trim();
            }
            else if (context.Request.Headers.TryGetValue(TestPsNoHeader, out var headerVal) &&
                     !string.IsNullOrWhiteSpace(headerVal))
            {
                overridePsNo = headerVal.ToString().Trim();
            }

            if (!string.IsNullOrWhiteSpace(overridePsNo) && overridePsNo.Length <= 50)
            {
                var activeRole = context.Request.Cookies.TryGetValue(TestRoleCookie, out var roleVal) &&
                                 !string.IsNullOrWhiteSpace(roleVal)
                    ? roleVal.Trim()
                    : "Requester";

                var claims = new[]
                {
                    new Claim("psno", overridePsNo),
                    new Claim("active_role", activeRole),
                    new Claim(ClaimTypes.Name, $"DEV-TEST\\{overridePsNo}")
                };
                var identity = new ClaimsIdentity(claims, authenticationType: "DevTestOverride");
                context.User = new ClaimsPrincipal(identity);
            }
        }

        await _next(context);
    }
}
#endif
