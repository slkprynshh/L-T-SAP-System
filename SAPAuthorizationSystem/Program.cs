using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Negotiate;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using SAPAuthorizationSystem.Authorization;
using SAPAuthorizationSystem.Configuration;
using SAPAuthorizationSystem.Data;
using SAPAuthorizationSystem.Services;
using SAPAuthorizationSystem.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Strongly typed configuration options (no hardcoded secrets)
builder.Services.Configure<AttachmentSettings>(
    builder.Configuration.GetSection(AttachmentSettings.SectionName));
builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection(EmailSettings.SectionName));
builder.Services.Configure<AdminAuthSettings>(
    builder.Configuration.GetSection(AdminAuthSettings.SectionName));

// Configure multipart and Kestrel limits to allow a 5 MB attachment plus form overhead (10 MB)
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 10L * 1024 * 1024;
    options.ValueLengthLimit = 1024 * 1024;
});
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 10L * 1024 * 1024;
});

// Entity Framework Core - Microsoft SQL Server (SAPAuthorizationDB)
// Do NOT auto-create or auto-migrate an existing production database on startup.
// Fail fast in non-Development environments if DefaultConnection is missing.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    if (!builder.Environment.IsDevelopment())
    {
        throw new InvalidOperationException(
            "ConnectionStrings:DefaultConnection must be configured via environment variables or secret management in non-Development environments.");
    }
    connectionString = "Server=localhost;Database=SAPAuthorizationDB;Trusted_Connection=True;TrustServerCertificate=True;";
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// Enterprise Windows Authentication (Negotiate) - preserves AD/IIS enterprise SSO
builder.Services.AddAuthentication(NegotiateDefaults.AuthenticationScheme)
    .AddNegotiate();

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    options.AddPolicy("AdminOnly", policy =>
        policy.Requirements.Add(new AdminRequirement()));
});
builder.Services.AddScoped<IAuthorizationHandler, AdminAuthorizationHandler>();

// Anti-forgery header configuration for AJAX / Fetch POST requests
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

// Dependency Injection: database-dependent services are ALWAYS Scoped
builder.Services.AddScoped<IMasterDataService, MasterDataService>();
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<IAttachmentService, AttachmentService>();
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddScoped<IFileAntivirusScanner, DevelopmentNoOpAntivirusScanner>();
}
else
{
    builder.Services.AddScoped<IFileAntivirusScanner, FailClosedAntivirusScanner>();
}
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<RequestService>();
builder.Services.AddScoped<IRequestService>(sp => sp.GetRequiredService<RequestService>());
builder.Services.AddScoped<IApprovalService, ApprovalService>();

builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddMemoryCache();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSingleton<PasswordHasher<object>>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("AdminLoginLimiter", httpContext =>
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var user = httpContext.User.Identity?.Name ?? "anonymous";
        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: $"{ip}:{user}",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
});
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(15);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});
builder.Services.AddRazorPages();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Enterprise OWASP security headers with per-request CSP nonce (no 'unsafe-inline' for scripts)
app.Use(async (context, next) =>
{
    var nonceBytes = RandomNumberGenerator.GetBytes(16);
    var nonce = Convert.ToBase64String(nonceBytes);
    context.Items["CspNonce"] = nonce;

    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "SAMEORIGIN";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    context.Response.Headers["X-XSS-Protection"] = "0";
    context.Response.Headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";
    context.Response.Headers["Content-Security-Policy"] =
        $"default-src 'self'; img-src 'self' data:; style-src 'self' 'nonce-{nonce}' 'unsafe-inline'; script-src 'self' 'nonce-{nonce}'; font-src 'self'; frame-ancestors 'self'; form-action 'self';";
    await next();
});

app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseSession();

app.UseAuthentication();
#if DEBUG
// DEV-ONLY: Local PS No. switcher cookie/header middleware (never compiled in Release).
if (app.Environment.IsDevelopment())
{
    app.UseMiddleware<SAPAuthorizationSystem.Middleware.DevTestIdentityMiddleware>();
}
#endif
app.UseAuthorization();

app.MapRazorPages();

#if DEBUG
if (app.Environment.IsDevelopment())
{
    app.MapGet("/dev/switch-user", (HttpContext httpContext, string psNo, string? returnUrl) =>
    {
        var normalized = (psNo ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalized) || normalized.Length > 50)
        {
            return Results.BadRequest("Invalid PS No.");
        }

        httpContext.Response.Cookies.Append(
            SAPAuthorizationSystem.Middleware.DevTestIdentityMiddleware.TestPsNoCookie,
            normalized,
            new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Strict,
                Secure = httpContext.Request.IsHttps,
                IsEssential = true,
                MaxAge = TimeSpan.FromHours(4)
            });

        var safeReturn = (!string.IsNullOrWhiteSpace(returnUrl) && returnUrl.StartsWith("/") && !returnUrl.StartsWith("//"))
            ? returnUrl
            : "/Approvals/Index";
        return Results.Redirect(safeReturn);
    });

    app.MapPost("/dev/switch-user", async (HttpContext httpContext, IAntiforgery antiforgery) =>
    {
        await antiforgery.ValidateRequestAsync(httpContext);
        var form = await httpContext.Request.ReadFormAsync();
        var normalized = form["psNo"].ToString().Trim();
        var returnUrl = form["returnUrl"].ToString();

        if (string.IsNullOrWhiteSpace(normalized) || normalized.Length > 50)
        {
            return Results.BadRequest("Invalid PS No.");
        }

        httpContext.Response.Cookies.Append(
            SAPAuthorizationSystem.Middleware.DevTestIdentityMiddleware.TestPsNoCookie,
            normalized,
            new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Strict,
                Secure = httpContext.Request.IsHttps,
                IsEssential = true,
                MaxAge = TimeSpan.FromHours(4)
            });

        var safeReturn = (!string.IsNullOrWhiteSpace(returnUrl) && returnUrl.StartsWith("/") && !returnUrl.StartsWith("//"))
            ? returnUrl
            : "/Approvals/Index";
        return Results.Redirect(safeReturn);
    });

    app.MapPost("/dev/reset-user", async (HttpContext httpContext, IAntiforgery antiforgery) =>
    {
        await antiforgery.ValidateRequestAsync(httpContext);
        httpContext.Response.Cookies.Delete(
            SAPAuthorizationSystem.Middleware.DevTestIdentityMiddleware.TestPsNoCookie);
        return Results.Redirect("/Approvals/Index");
    });

    app.MapGet("/dev/reset-user", (HttpContext httpContext) =>
    {
        httpContext.Response.Cookies.Delete(
            SAPAuthorizationSystem.Middleware.DevTestIdentityMiddleware.TestPsNoCookie);
        return Results.Redirect("/Approvals/Index");
    });
}
#endif

// Server-side Admin Login modal verification endpoint:
// Rate-limited (5 req/min), 15-min lockout after 5 consecutive failures, salted PBKDF2 hash, CSRF protection.
app.MapPost("/Account/VerifyAdmin", async (
    HttpContext httpContext,
    IAntiforgery antiforgery,
    IOptions<AdminAuthSettings> adminOptions,
    PasswordHasher<object> passwordHasher,
    IMemoryCache memoryCache,
    ILoggerFactory loggerFactory) =>
{
    var logger = loggerFactory.CreateLogger("VerifyAdmin");
    await antiforgery.ValidateRequestAsync(httpContext);

    var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    var userKey = httpContext.User.Identity?.Name ?? "anonymous";
    var failKey = $"admin_fail:{ip}:{userKey}";
    var lockKey = $"admin_lock:{ip}:{userKey}";

    if (memoryCache.TryGetValue(lockKey, out _))
    {
        logger.LogWarning("Locked-out Admin login attempt blocked from {Ip} ({User}).", ip, userKey);
        return Results.Json(
            new { success = false, message = "Too many failed attempts. Please try again in 15 minutes." },
            statusCode: StatusCodes.Status429TooManyRequests);
    }

    var payload = await httpContext.Request.ReadFromJsonAsync<AdminLoginPayload>();
    var settings = adminOptions.Value;

    if (string.IsNullOrWhiteSpace(settings.AdminId) || string.IsNullOrWhiteSpace(settings.PasswordHash))
    {
        return Results.BadRequest(new { success = false, message = "Admin credentials are not configured on the server." });
    }

    var submittedId = (payload?.AdminId ?? string.Empty).Trim();
    var submittedPassword = payload?.Password ?? string.Empty;

    var idMatch = CryptographicOperations.FixedTimeEquals(
        Encoding.UTF8.GetBytes(submittedId),
        Encoding.UTF8.GetBytes(settings.AdminId.Trim()));

    var verifyResult = passwordHasher.VerifyHashedPassword(new object(), settings.PasswordHash.Trim(), submittedPassword);
    var passwordMatch = verifyResult != PasswordVerificationResult.Failed;

    if (!idMatch || !passwordMatch)
    {
        var fails = memoryCache.GetOrCreate(failKey, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15);
            return 0;
        }) + 1;
        memoryCache.Set(failKey, fails, TimeSpan.FromMinutes(15));

        if (fails >= 5)
        {
            memoryCache.Set(lockKey, true, TimeSpan.FromMinutes(15));
            logger.LogWarning("Admin login locked out for 15 minutes after {Fails} consecutive failures from {Ip} ({User}).", fails, ip, userKey);
            return Results.Json(
                new { success = false, message = "Too many failed attempts. Admin login is locked for 15 minutes." },
                statusCode: StatusCodes.Status429TooManyRequests);
        }

        logger.LogWarning("Invalid Admin login attempt ({Fails}/5) from {Ip} ({User}).", fails, ip, userKey);
        return Results.Unauthorized();
    }

    memoryCache.Remove(failKey);
    memoryCache.Remove(lockKey);

    var tab = (payload?.Tab ?? "companies").Trim().ToLowerInvariant();
    if (tab is not ("companies" or "modules" or "processes" or "powerusers" or "hods"))
    {
        tab = "companies";
    }

    httpContext.Session.SetString("ShaktiAdminAuthenticated", "true");
    httpContext.Session.SetString("ShaktiAdminId", settings.AdminId.Trim());
    httpContext.Session.SetString("ShaktiAdminUnlockedTab", tab);

    return Results.Ok(new { success = true, tab });
}).RequireRateLimiting("AdminLoginLimiter");

app.MapPost("/Account/LogoutAdmin", async (
    HttpContext httpContext,
    IAntiforgery antiforgery) =>
{
    await antiforgery.ValidateRequestAsync(httpContext);
    httpContext.Session.Remove("ShaktiAdminAuthenticated");
    httpContext.Session.Remove("ShaktiAdminId");
    httpContext.Session.Remove("ShaktiAdminUnlockedTab");
    return Results.Ok(new { success = true });
});

#if DEBUG
if (app.Environment.IsDevelopment())
{
    app.MapPost("/dev/switch-role", async (
        HttpContext httpContext,
        IOptions<AdminAuthSettings> adminOptions,
        PasswordHasher<object> passwordHasher) =>
    {
        var payload = await httpContext.Request.ReadFromJsonAsync<DevRoleSwitchPayload>();
        var psNo = (payload?.PsNo ?? string.Empty).Trim();
        var password = payload?.Password ?? string.Empty;
        var role = (payload?.Role ?? "Requester").Trim();

        if (string.IsNullOrWhiteSpace(psNo) || string.IsNullOrWhiteSpace(password))
        {
            return Results.BadRequest(new { success = false, message = "User ID / PS No. and Password are required." });
        }

        if (role is not ("PowerUser" or "Hod" or "Requester"))
        {
            return Results.BadRequest(new { success = false, message = "Invalid role requested." });
        }

        var expectedHash = adminOptions.Value.PasswordHash?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(expectedHash) ||
            passwordHasher.VerifyHashedPassword(new object(), expectedHash, password) == PasswordVerificationResult.Failed)
        {
            return Results.Json(new { success = false, message = "Invalid credentials." }, statusCode: StatusCodes.Status401Unauthorized);
        }

        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            Secure = httpContext.Request.IsHttps,
            IsEssential = true,
            MaxAge = TimeSpan.FromHours(2)
        };

        httpContext.Response.Cookies.Append(
            SAPAuthorizationSystem.Middleware.DevTestIdentityMiddleware.TestPsNoCookie, psNo, cookieOptions);
        httpContext.Response.Cookies.Append(
            SAPAuthorizationSystem.Middleware.DevTestIdentityMiddleware.TestRoleCookie, role, cookieOptions);

        return Results.Ok(new { success = true, effectivePsNo = psNo, activeRole = role, redirectUrl = "/Approvals/Index" });
    });
}
#endif

app.Run();

internal sealed record AdminLoginPayload(string? AdminId, string? Password, string? Tab);
internal sealed record DevRoleSwitchPayload(string? PsNo, string? Password, string? Role);
