# Shakti – SAP Authorization Request System

**Organization:** Larsen & Toubro Limited  
**Business Division:** L&T Energy – CarbonLite Solutions  
**Technology Stack:** C#, ASP.NET Core 8.0 Razor Pages, HTML5, CSS3, JavaScript ES6+, Entity Framework Core 8, Microsoft SQL Server (`SAPAuthorizationDB`), MailKit SMTP

## Project Structure

- `database/SAPAuthorizationDB_schema.sql` — Idempotent, non-destructive 12-table SQL Server schema (`Company`, `SAPModule`, `RequestType`, `Process`, `PowerUser`, `HODAssignment`, `Department`, `Unit`, `Employee`, `SAPAuthorizationRequest`, `RequestApproval`, `RequestAttachment`). Uses `PsNo` consistently with no `ProcessLevel`, no `EmployeeID`/`EmployeeNo`/`PSID`, and no email tables.
- `SAPAuthorizationSystem/` — ASP.NET Core 8.0 Razor Pages web application.
  - `Constants/` — Centralized status, approval status, role, and size/length constants.
  - `Models/` — 12 strongly typed entity models.
  - `Data/` — `ApplicationDbContext` and Fluent API `EntityConfigurations`.
  - `Configuration/` — `AttachmentSettings` and `EmailSettings` options classes.
  - `ViewModels/` — Input models, details/status view models, paging, and result wrappers.
  - `Services/` — `MasterDataService`, `EmployeeService`, `AttachmentService`, `EmailService`, `RequestService`, `ApprovalService`.
  - `Pages/` — Shared corporate layout partials (`_CorporateHeader`, `_NavigationBar`, `_CorporateFooter`, `_ApprovalTimeline`) and pages:
    - `/Index` (Home dashboard)
    - `/SAPAuthorization/Create` (7-section request form + dependent dropdown handlers)
    - `/SAPAuthorization/MyRequests` (filterable, paginated status page)
    - `/SAPAuthorization/Details/{id}` (workflow timeline + authorized attachment download)
    - `/Approvals/Index` (Power User / HOD approval dashboard)
    - `/Approvals/Review/{id}` (`OnPostApproveAsync` / `OnPostRejectAsync` handlers)
    - `/Reports/Index` (KPI & breakdown summaries)
    - `/MasterData/Index` (Admin-only read-only master configuration viewer)
  - `wwwroot/` — Self-hosted CSS design system, vanilla ES6+ JavaScript, and branding imagery.
- `SAPAuthorizationSystem.Tests/` — xUnit test project covering validation, constants, leading-zero preservation, and attachment security rules.

## Prerequisites & Setup

1. **Install .NET 8 SDK** (this environment currently does not have `dotnet` installed in PATH).
2. **Deploy SQL Server Schema** (non-destructive; review against your existing `SAPAuthorizationDB` before running):
   ```powershell
   sqlcmd -S localhost -E -C -i database\SAPAuthorizationDB_schema.sql
   ```
3. **Configure Secrets / Connection String** (never commit credentials):
   ```powershell
   cd SAPAuthorizationSystem
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=<server>;Database=SAPAuthorizationDB;Trusted_Connection=True;TrustServerCertificate=True;"
   dotnet user-secrets set "EmailSettings:Enabled" "true"
   dotnet user-secrets set "EmailSettings:SmtpHost" "<smtp-host>"
   dotnet user-secrets set "EmailSettings:SenderAddress" "<sender-email>"
   dotnet user-secrets set "EmailSettings:FinalApprovalRecipient" "<recipient-email>"
   ```
4. **Replace Placeholder Logo**: Replace `SAPAuthorizationSystem/wwwroot/images/lt-logo-placeholder.svg` with the official L&T Energy corporate SVG/PNG asset from Corporate Communications.
5. **Restore, Build, Test, and Run**:
   ```powershell
   dotnet restore SAPAuthorizationSystem.slnx
   dotnet build SAPAuthorizationSystem.slnx
   dotnet test SAPAuthorizationSystem.slnx
   dotnet run --project SAPAuthorizationSystem\SAPAuthorizationSystem.csproj
   ```

## Security & Architecture Notes

- **Authentication**: Configured for Windows Authentication (`Negotiate` / IIS Windows Auth). `PsNo` is resolved strictly on the server from verified claims, `Employee.DomainUsername`, or email claim.
- **Attachments**: Stored outside `wwwroot` under `App_Data/Attachments` with GUID filenames, extension + MIME + magic-byte signature validation, max size `5,242,880` bytes (5 MB), and authorized download handler.
- **Concurrency & Idempotency**: Approval/rejection transitions use atomic conditional `ExecuteUpdateAsync` inside SQL transactions; request creation enforces unique `IdempotencyKey`.
- **Notifications**: Emails are sent strictly after DB transaction commit via MailKit SMTP. Failures are logged and surfaced as warnings without rolling back committed requests. (For durable retry guarantees across app restarts, integrate with an enterprise job queue such as Hangfire or Azure Service Bus.)
