# Safe Multi-User Windows Authentication Testing Guide

**Application:** Shakti – SAP Authorization Request System (`https://localhost:7240`)  
**Scope:** Local / Staging RBAC & Tab Isolation Verification

> **Credential Hygiene Rule:** Never store Windows usernames, passwords, domain credentials, NTLM/Kerberos hashes, or `appsettings.Development.json` secrets in source code, Git history, or test fixtures.

---

## 1. Approved Multi-User Testing Options

### Option A — Real Windows Test Accounts (Isolated Browser Profiles) *(Staging & Local)*
1. Create non-production local standard accounts (e.g., `qa_emp`, `qa_pu`, `qa_hod`) via Windows Settings / Control Panel.
2. Map each test account in `SAPAuthorizationDB` using synthetic `PsNo` values (no real employee PII):
   - Standard Employee: `IsAdmin = 0`, no active `PowerUser`/`HODAssignment` rows.
   - Power User: `IsAdmin = 0`, active row in `dbo.PowerUser`.
   - HOD: `IsAdmin = 0`, active row in `dbo.HODAssignment`.
   - Admin: `IsAdmin = 1`.
3. Launch an **isolated browser profile per user** so cookies, sessions, and storage never bleed across accounts:
   ```powershell
   # Run as a different Windows test account with its own isolated profile directory
   runas /user:LAPTOP-NAME\qa_pu "C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe --user-data-dir=C:\Temp\EdgeProfile_PU --inprivate https://localhost:7240"
   ```
   ```powershell
   runas /user:LAPTOP-NAME\qa_hod "C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe --user-data-dir=C:\Temp\EdgeProfile_HOD --inprivate https://localhost:7240"
   ```
4. Always use **HTTPS** (`https://localhost:7240`) so `Negotiate` / Kerberos runs over TLS.

---

### Option B — DEV-ONLY Local Test Identity Shim *(Local Dev Only)*
`Middleware/DevTestIdentityMiddleware.cs` is guarded by **four independent checks**:
1. `#if DEBUG` (excluded from `Release` builds entirely)
2. `ASPNETCORE_ENVIRONMENT == "Development"`
3. `Authentication:EnableDevelopmentHeaderAuth == true` (default is **`false`**)
4. Request must originate from loopback (`127.0.0.1` / `::1`)

To enable temporarily in local PowerShell (never commit `true` to Git):
```powershell
$env:Authentication__EnableDevelopmentHeaderAuth = "true"
dotnet run --project SAPAuthorizationSystem\SAPAuthorizationSystem.csproj --urls "https://localhost:7240"
```

---

## 2. Role & Tab Isolation Verification Matrix

| Scenario | Identity Tested | Expected Result |
|---|---|---|
| Employee submits request | Standard Employee | `200/302`, saved as `PendingPowerUser` |
| Employee tries `/MasterData/Index` | Standard Employee (`IsAdmin=0`) | **`403 Forbidden`** |
| Employee tries Power User approval | Standard Employee | **`403 Forbidden` / denied** |
| Power User verifies assigned request | Assigned Power User | Approves → `PendingHOD`, forwards to HOD |
| HOD attempts approval before Power User | Assigned HOD | **Blocked** (`Power User verification must be completed`) |
| HOD approves after Power User | Assigned HOD | Sees Power User comments, approves → `Approved` |
| Self-approval attempt | Employee == Approver `PsNo` | **Blocked** (Separation of Duties guard) |
| Tab unlock via `+` on `Companies` | Admin | Unlocks **`Companies` only** |
| Switch to `SAP Modules` after unlocking `Companies` | Admin | **`SAP Modules` starts locked** (`ShaktiAdminUnlockedTab` cleared) |
| Direct POST to locked tab (`SaveRecord`/`DeleteRecord`) | Any user | **`403 Forbidden`** |
| Soft delete & restore in unlocked tab | Admin | Marks `IsActive = 0`; `Restore` sets `IsActive = 1` |

---

## 3. Security & Confidentiality Notes

- **Session & Cache Isolation:** Always pass a distinct `--user-data-dir` and `--inprivate` / `--incognito` flag per Windows test user.
- **Header & Telemetry Hygiene:** `DevTestIdentityMiddleware` never logs `X-Dev-Test-PsNo`, auth headers, cookies, or SIDs. Avoid logging `PsNo` or request bodies in client error messages.
- **Transport Security:** Run with `dotnet dev-certs https --trust` and prefer `https://localhost:7240` over cleartext HTTP.
- **No Production PII:** Keep local/staging `SAPAuthorizationDB` strictly anonymized.

---

## 4. Cleanup & Teardown Checklist

- [ ] Close all isolated browser test windows and delete temporary profile folders (`C:\Temp\EdgeProfile_*`).
- [ ] Unset the dev flag: `Remove-Item Env:Authentication__EnableDevelopmentHeaderAuth -ErrorAction SilentlyContinue`.
- [ ] Confirm `Authentication:EnableDevelopmentHeaderAuth` is `false` in `appsettings.json` and `appsettings.Development.json`.
- [ ] Confirm no passwords, tokens, or secrets appear in `git diff` / `git status` before committing.
- [ ] Deploy staging/production using **`Release`** configuration (`dotnet publish -c Release`), which strips `DevTestIdentityMiddleware` at compile time.
