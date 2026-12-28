#if DEBUG
using System.Net;
using System.Security.Claims;

namespace SAPAuthorizationSystem.Middleware;

/// <summary>
/// DEV-ONLY middleware for repeatable local multi-user RBAC testing WITHOUT
/// storing real Windows passwords or domain credentials.
///
/// Strictly disabled unless ALL conditions are true:
///   1. Compiled in DEBUG configuration (#if DEBUG)
///   2. ASPNETCORE_ENVIRONMENT == "Development"
///   3. Authentication:EnableDevelopmentHeaderAuth == true (default: false)
///   4. Request originates from loopback (localhost / 127.0.0.1 / ::1)
///
/// Never logs headers, tokens, SIDs, or credentials.
/// </summary>
public sealed class DevTestIdentityMiddleware
{
    public const string TestPsNoHeader = "X-Dev-Test-PsNo";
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
            IPAddress.IsLoopback(remoteIp) &&
            context.Request.Headers.TryGetValue(TestPsNoHeader, out var headerValues))
        {
            var testPsNo = headerValues.ToString().Trim();
            if (!string.IsNullOrWhiteSpace(testPsNo) && testPsNo.Length <= 50)
            {
                var claims = new[]
                {
                    new Claim("psno", testPsNo),
                    new Claim(ClaimTypes.Name, $"DEV-TEST\\{testPsNo}")
                };
                var identity = new ClaimsIdentity(claims, authenticationType: "DevTestHeader");
                context.User = new ClaimsPrincipal(identity);
            }
        }

        await _next(context);
    }
}
#endif
