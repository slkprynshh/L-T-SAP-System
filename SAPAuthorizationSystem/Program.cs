using Microsoft.AspNetCore.Authentication.Negotiate;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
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
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (!string.IsNullOrWhiteSpace(connectionString))
{
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlServer(connectionString));
}
else
{
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlServer("Server=localhost;Database=SAPAuthorizationDB;Trusted_Connection=True;TrustServerCertificate=True;"));
}

// Enterprise Windows Authentication (Negotiate) - preserves AD/IIS enterprise SSO
builder.Services.AddAuthentication(NegotiateDefaults.AuthenticationScheme)
    .AddNegotiate();

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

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
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<RequestService>();
builder.Services.AddScoped<IRequestService>(sp => sp.GetRequiredService<RequestService>());
builder.Services.AddScoped<IApprovalService, ApprovalService>();

builder.Services.AddRazorPages();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Basic enterprise security headers
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "SAMEORIGIN";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});

app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();

app.Run();
