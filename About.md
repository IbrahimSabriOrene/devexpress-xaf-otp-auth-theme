# Devexpress XAF Blazor OTP Sample

## DevExpress docs Q/A map (implementation references)

| Question | DevExpress docs link | Where used in this repo |
| --- | --- | --- |
| How does XAF authentication work in general? | [Authentication (XAF Security)](https://docs.devexpress.com/eXpressAppFramework/119064/data-security-and-safety/security-system/authentication) | `DevexpressXAFBlazorOtp.Blazor.Server/Startup.cs`, `DevexpressXAFBlazorOtp.WebApi/Startup.cs` |
| Which user type supports external login info (`UserLoginInfoType`) and related security integration? | [OAuth and ApplicationUser support](https://docs.devexpress.com/eXpressAppFramework/402197) | `ApplicationUser : ISecurityUserWithLoginInfo`, `options.UserLoginInfoType = typeof(ApplicationUserLoginInfo);` |
| How should permission cache/reload be configured in XAF security strategy? | [SecurityStrategy.PermissionsReloadMode](https://docs.devexpress.com/eXpressAppFramework/DevExpress.ExpressApp.Security.SecurityStrategy.PermissionsReloadMode) | Security setup in `Startup.cs` (`NoCache` / `CacheOnFirstAccess`) |
| Why are EF Core proxy options required for proper XAF object behavior? | [XAF EF Core proxy guidance](https://docs.devexpress.com/eXpressAppFramework/404519/) | `UseChangeTrackingProxies()`, `UseObjectSpaceLinkProxies()`, `UseLazyLoadingProxies()` |
| Where do custom logon-window controllers fit in XAF module architecture? | [ModuleBase extensibility](https://docs.devexpress.com/eXpressAppFramework/DevExpress.ExpressApp.ModuleBase) | `CreateCustomLogonWindowControllers`, `OtpLogonController` |

This project contains a two-step OTP logon flow for a DevExpress XAF Blazor application, ported from a production-style implementation in `EpochxInsights`. The Blazor app also includes a **custom glass-style shell** (frame templates + `site.css`) and the **`DxDialogProvider` / `Router` wiring** needed for standard XAF confirmation dialogs and tabbed-MDI tab close.

## Versions used

- .NET: `net8.0`
- DevExpress packages: `25.1.9`
  - Source: `Directory.Packages.props`
- EF Core: `8.0.11`
- Npgsql EF Core provider: `8.0.11`

## Step-by-step: run this project

### 1) Prerequisites

- Install .NET 8 SDK.
- Install DevExpress NuGet feed access (licensed machine).
- Ensure PostgreSQL is reachable.

### 2) Prepare PostgreSQL databases

Use your PostgreSQL admin tool and create:

- `DevexpressOTP`
- `DevexpressOTP_EasyTest`
- `DevexpressOTP_company1`
- `DevexpressOTP_company2`

### 3) Confirm connection settings

Default config in this repo points to:

- Host: `192.168.1.8`
- Port: `5432`
- User: `postgres`
- Password: `1Qaz2Wsx123`

If needed, update:

- `DevexpressXAFBlazorOtp.Blazor.Server/appsettings.json`
- `DevexpressXAFBlazorOtp.WebApi/appsettings.json`

### 4) Build solution projects

Run:

- `dotnet build DevexpressXAFBlazorOtp.Module/DevexpressXAFBlazorOtp.Module.csproj`
- `dotnet build DevexpressXAFBlazorOtp.WebApi/DevexpressXAFBlazorOtp.WebApi.csproj`
- `dotnet build DevexpressXAFBlazorOtp.Blazor.Server/DevexpressXAFBlazorOtp.Blazor.Server.csproj`

### 5) Bootstrap tenant host data (important)

Run Web API once with PostgreSQL profile (this initializes host multi-tenancy schema/seed path):

- `dotnet run --project DevexpressXAFBlazorOtp.WebApi --launch-profile WebApi-PostgreSql`

Stop it after startup succeeds.

### 6) Run Blazor app

Start Blazor with PostgreSQL profile:

- `dotnet run --project DevexpressXAFBlazorOtp.Blazor.Server --launch-profile Blazor-PostgreSql`

### 7) Login and OTP test

Try a seeded tenant user:

- Username: `Admin@company1.com`
- Password: *(empty)*
- OTP: `13579`

Flow:
1. Submit username/password.
2. OTP screen appears.
3. Enter `13579` and submit.

## Glass shell & Blazor UI (customizations in this repo)

This sample uses a custom **glass-style** shell for XAF Blazor: custom frame templates, scoped CSS, and a few structural fixes so DevExpress controls behave correctly with the theme.

### Templates (main window)

- **`DevexpressXAFBlazorOtp.Blazor.Server/Templates/GlassShell.razor`** — Main window layout: top bar, sidebar, tabbed MDI or single view. The header is wrapped in **`div.glass-chrome`** so the chrome (header and in-DOM menus such as the account menu) stacks **above** **`div.glass-workspace`** and does not lose clicks where the layout overlaps.
- **`DevexpressXAFBlazorOtp.Blazor.Server/Templates/GlassMainFormTemplate.cs`** — Registers the shell and tabbed MDI behavior (see also nested/detail/popup templates in the same folder).

### Scoped CSS (`site.css`)

Most UI overrides live in **`DevexpressXAFBlazorOtp.Blazor.Server/wwwroot/css/site.css`**, scoped under **`#main-window-template-component`** (and often **`.glass-main`**) so they apply to the main shell without fighting global DevExpress styles.

Areas covered include:

- **Header chrome** — `.glass-chrome` uses `position: relative` and a high **`z-index`** so the top bar and account/user actions stay clickable above the workspace.
- **Tabbed MDI** — Extra rules for **`.glass-main.tabbed-mdi`** tab strip close controls (`.xaf-close-tab-button`, `.dxbl-tabs-close-button`, `.xaf-tab-header-template-clickable`): **`pointer-events: auto`** and a small **`z-index`** so tab close (X) hits the button and not a scroll/overlay layer.
- **Sidebar / navigation** — Accordion and nav items: hover/selected colors, readability, interaction with `.xaf-nav-item` / `.xaf-navigation-link-click-area`.
- **Data grid & pager** — Glass-tinted grid surface, header row, pager tokens when the optional Theme Switcher “glass” asset is not loaded.
- **Portaled popups** — Filter menus, list boxes, dropdowns, and export “item list” under `dxbl-popup-root` (tokens aligned with the glass palette because those nodes are **not** descendants of `.glass-main`).
- **Editors** — Combo box host + chevron strip, nested **`.dxbl-text-edit-input`** vs **`glass-theme.css`** rules that would double-border inputs; full-text search / grid search box styling.
- **Checkboxes** — Narrow rules so broad “input” theme styles do not break DevExpress checkbox markup.

Optional theme file referenced in places: **`wwwroot/css/glass-theme.css`** (when loaded via Theme Switcher).

### DevExpress Blazor dialogs & tab close / unsaved changes

XAF confirmations (including **close tab with unsaved changes**) rely on **`IDialogService`** and the DevExpress **`DxDialogProvider`** host.

**Important:** `DxDialogProvider` must **wrap** the **`Router`** (be an **ancestor** of `RouteView` / XAF content), not sit as a **sibling** next to `Router`. Otherwise the dialog service or its UI may not reach the main window, and tab close can appear to do **nothing** (no dialog, tab does not close).

Implementation: **`DevexpressXAFBlazorOtp.Blazor.Server/App.razor`** — `<DxDialogProvider ZIndex="21000">` wraps the full `<Router>...</Router>`.

### CSS class index (optional tooling)

Under **`DevexpressXAFBlazorOtp.Blazor.Server/css-class-index/`** there is an extracted index of classes from bundled/runtime CSS (see **`README.md`** there). The repo may include **`scripts/query_css_index.py`** to query those indexes when debugging selectors.

### Build / run tips

- If **`MSB3026` / “file is locked”** or copy errors appear, **stop** the running Blazor process (or any `dotnet watch` for this solution) and rebuild. On Windows, stopping **`DevexpressXAFBlazorOtp.Blazor.Server`** and **`dotnet` processes** whose command line includes this repo path or `watch` clears the lock.
- Typical run: `dotnet run --project DevexpressXAFBlazorOtp.Blazor.Server --launch-profile Blazor-PostgreSql` (see **Launch profiles** below).

## What this implementation does

- Keeps standard username/password authentication as step 1.
- Requires OTP as step 2 when the user has OTP enabled.
- Persists hashed OTP codes in the database.
- Uses the same XAF logon action for both steps (no custom login page required).
- Preserves password between steps via custom logon parameters.

## OTP flow (high level)

1. User enters username/password and clicks **Log In**.
2. `OnUserValidated` runs in `Startup`:
   - If user OTP policy is `NA` or `Bypass`, logon continues.
   - If user OTP policy is `Email` or `Sms`, an OTP record is created (or reused if still active), and authentication is interrupted intentionally.
3. Logon UI switches to OTP mode:
   - Username and password are hidden.
   - OTP field is shown.
   - Accept button caption changes to **Submit OTP**.
4. User enters OTP and clicks **Submit OTP**.
5. OTP is verified against hashed value:
   - If valid and not expired: mark as used, clear OTP flags, complete login.
   - If invalid/expired: show user-friendly auth error.

## Key files

### Blazor UI (glass shell, dialogs, styling)

- `DevexpressXAFBlazorOtp.Blazor.Server/App.razor` — DevExpress `DxDialogProvider` wraps `Router` (required for XAF `IDialogService` / confirmations and tab close prompts).
- `DevexpressXAFBlazorOtp.Blazor.Server/Templates/GlassShell.razor` — Main window shell; `glass-chrome` wrapper for header vs workspace stacking.
- `DevexpressXAFBlazorOtp.Blazor.Server/Templates/GlassMainFormTemplate.cs` — Main form template and tabbed MDI wiring to the shell.
- `DevexpressXAFBlazorOtp.Blazor.Server/wwwroot/css/site.css` — Scoped glass overrides for shell, grid, popups, editors, tab strip, etc.
- `DevexpressXAFBlazorOtp.Blazor.Server/wwwroot/css/glass-theme.css` — Optional glass theme (when enabled via Theme Switcher).

### OTP / security

- `DevexpressXAFBlazorOtp.Module/Authentication/AuthenticationOtpLogonParameters.cs`
  - Adds `OtpCode`, `IsOtpStep`, `CachedPassword`.
  - Uses XAF `Appearance` rules to control visible fields per step.

- `DevexpressXAFBlazorOtp.Module/Controllers/OtpLogonController.cs`
  - Controls Accept button caption (`Log In` / `Submit OTP`).
  - Restores cached password on OTP step before submit.

- `DevexpressXAFBlazorOtp.Module/BusinessObjects/OtpType.cs`
  - Per-user OTP policy enum (`NA`, `Bypass`, `Email`, `Sms`).

- `DevexpressXAFBlazorOtp.Module/BusinessObjects/TwoFactorAuth.cs`
  - Stores OTP hash, expiry, usage, user link.

- `DevexpressXAFBlazorOtp.Module/Utilities/OtpHashHelper.cs`
  - Hash/verify OTP with PBKDF2 + per-code salt.

- `DevexpressXAFBlazorOtp.Blazor.Server/Startup.cs`
  - Registers custom logon parameters:
    - `options.LogonParametersType = typeof(AuthenticationOtpLogonParameters);`
  - Implements OTP gate in `options.Events.OnUserValidated`.

- `DevexpressXAFBlazorOtp.Module/Module.cs`
  - Registers `TwoFactorAuth` exported type.
  - Attaches `OtpLogonController` to logon window controllers.

## Build status

Verified locally:

- `dotnet build DevexpressXAFBlazorOtp.Module/DevexpressXAFBlazorOtp.Module.csproj` ✅
- `dotnet build DevexpressXAFBlazorOtp.Blazor.Server/DevexpressXAFBlazorOtp.Blazor.Server.csproj` ✅

## Database modes

This sample supports two runtime providers via config:

- `DatabaseProvider=PostgreSql` (default behavior)
- `DatabaseProvider=SqlServer` (LocalDB style)

If `DatabaseProvider` is not set, PostgreSQL is used.

Default PostgreSQL setup in this repo now targets:

- Host: `192.168.1.8`
- Port: `5432`
- Main DB: `DevexpressOTP`
- EasyTest DB: `DevexpressOTP_EasyTest`

Tenant databases created by updater use:

- `DevexpressOTP_company1`
- `DevexpressOTP_company2`

## Launch profiles (ready to use)

### Blazor Server

File: `DevexpressXAFBlazorOtp.Blazor.Server/Properties/launchSettings.json`

- `Blazor-PostgreSql`
  - Uses `DatabaseProvider=PostgreSql`
  - Uses your PostgreSQL connection string
  - URLs: `https://localhost:7001` / `http://localhost:7000`

- `Blazor-LocalDb`
  - Uses `DatabaseProvider=SqlServer`
  - Uses LocalDB connection string
  - URLs: `https://localhost:7101` / `http://localhost:7100`

### Web API

File: `DevexpressXAFBlazorOtp.WebApi/Properties/launchSettings.json`

- `WebApi-PostgreSql`
  - Uses `DatabaseProvider=PostgreSql`
  - Uses your PostgreSQL connection string
  - URLs: `https://localhost:7201` / `http://localhost:7200`

- `WebApi-LocalDb`
  - Uses `DatabaseProvider=SqlServer`
  - Uses LocalDB connection string
  - URLs: `https://localhost:7301` / `http://localhost:7300`

## Running from CLI

You can launch with explicit profile names:

- Blazor + PostgreSQL:
  - `dotnet run --project DevexpressXAFBlazorOtp.Blazor.Server --launch-profile Blazor-PostgreSql`
- Blazor + LocalDB:
  - `dotnet run --project DevexpressXAFBlazorOtp.Blazor.Server --launch-profile Blazor-LocalDb`
- WebApi + PostgreSQL:
  - `dotnet run --project DevexpressXAFBlazorOtp.WebApi --launch-profile WebApi-PostgreSql`
- WebApi + LocalDB:
  - `dotnet run --project DevexpressXAFBlazorOtp.WebApi --launch-profile WebApi-LocalDb`

## Demo behavior in this sample

- OTP policy is driven by `ApplicationUser.OtpType`.
- Seeded users are configured with `OtpType = Sms`.
- OTP code generation in current sample flow is intentionally static (`13579`) for developer demo/tutorial convenience.
- OTP hashes are persisted; plain OTP is never stored.

## Production hardening checklist

Before using this outside demo scenarios:

- Replace static OTP with cryptographically random OTP generation.
- Send OTP via trusted channel (email/SMS provider).
- Add resend throttling and rate limits.
- Add lockout/backoff for repeated invalid OTP attempts.
- Add auditing/monitoring around OTP issuance and validation.
- Tune OTP expiry window and stale-token cleanup policy.

## How to test quickly

1. Run Blazor Server project.
2. Log in with a seeded user (for example `Admin@company1.com`) that has:
   - valid username/password
   - `OtpType = Sms` (seed default in this sample)
3. First submit moves UI to OTP step.
4. Enter `13579` and submit.
5. Authentication should complete.

If user has `OtpType = NA` or `Bypass`, login should complete in one step.
