# DevExpress XAF Blazor OTP + Custom Theme Sample

# Hello, I won't be able to continue working on this project due to an increased workload at my primary job. So if anyone would like to continue on this project let me know via mail (ibrahimsabriorene@protonmail.com) or linkedln  https://www.linkedin.com/in/ibrahimorene/

Two-step OTP (2FA) authentication for DevExpress XAF Blazor, plus a custom glass-style UI theme
and Blazor-specific infrastructure fixes.

The authentication half has been extracted into three reusable, independently packable
libraries — `Orene.Xaf.Otp.*` — so it can be dropped into another XAF application without taking
the sample with it. The rest of the repository is the host application that demonstrates them
and the theming work.

OTP is added as a **second step on top of** XAF's standard authentication, not a replacement:
no custom login page, no forked security strategy.

## The packages

```
        DevExpress: SecurityModule + ConditionalAppearanceModule
                              ▲
                     OtpModule  (Orene.Xaf.Otp.Core)
                     ▲                        ▲
          OtpEmailSmsModule            AuthenticatorModule
                     ▲                        ▲
                     └────────┬───────────────┘
                    DevexpressXAFBlazorOtpModule (this sample)
```

| Package | What it gives you |
|---|---|
| **[Orene.Xaf.Otp.Core](Orene.Xaf.Otp.Core)** | The contract and the logon mechanics — `IOtpUser`, `IOtpFactorProvider`, the two-step logon view and controller, `UseOtp()`, shared PBKDF2 hashing. No persistent types, no UI-platform dependency. |
| **[Orene.Xaf.Otp.EmailSms](Orene.Xaf.Otp.EmailSms/README.md)** | Codes you send. Stores only a hash; you supply an `IOtpCodeSender`. One registration per channel. |
| **[Orene.Xaf.Otp.Authenticator](Orene.Xaf.Otp.Authenticator/README.md)** | Codes from an authenticator app. TOTP (RFC 6238), QR provisioning, encrypted secrets, one-time recovery codes. |

Factors are resolved **by name** from DI, so adding one is a registration in your own assembly —
never an edit to these packages.

Each factor package has its own README with full setup instructions.

## Key features

**Authentication**
- Two-step OTP folded into the standard XAF login flow — custom logon parameters and controller, no custom login page
- Email / SMS codes: hashed at rest (PBKDF2), expirable, single-use, superseded on reissue
- Authenticator app: TOTP with drift tolerance, replay protection, Data Protection–encrypted secrets
- Ten one-time recovery codes, regenerable, in an alphabet that survives being read off paper
- Self-service enrollment only — an administrator cannot bind a second factor to someone else's account
- Lockout accounting that charges a strike for a wrong code and nothing else

**UI / infrastructure**
- Custom glass-style UI theme (frame templates + scoped CSS)
- Proper DevExpress Blazor dialog integration (DxDialogProvider + Router fix)
- Tabbed MDI and UI interaction fixes (z-index, pointer events, overlays)
- Multi-tenancy aware, with a documented escape hatch for host-level sign-in
- Multi-database support (PostgreSQL default, optional SQL Server)

## Tech stack

- .NET 8 / EF Core 8
- DevExpress XAF Blazor 26.1
- PostgreSQL (default) / SQL Server (optional)
- xUnit

## Repository layout

| Project | Role |
|---|---|
| `Orene.Xaf.Otp.Core` | OTP contract + logon mechanics (packable) |
| `Orene.Xaf.Otp.EmailSms` | Delivered-code factor (packable) |
| `Orene.Xaf.Otp.Authenticator` | TOTP factor (packable) |
| `Orene.Xaf.Otp.Authenticator.Tests` | Unit tests for the TOTP stack and hashing |
| `DevexpressXAFBlazorOtp.Module` | Sample app: `ApplicationUser`, DbContext, enrollment UI, seed data |
| `DevexpressXAFBlazorOtp.Blazor.Server` | Blazor host: startup wiring, glass theme, templates |
| `DevexpressXAFBlazorOtp.WebApi` | Web API host |
| `DevexpressXAFBlazorOtp.E2E.Tests` | End-to-end tests |

## Running the sample

```bash
dotnet build DevexpressXAFBlazorOtp.sln
dotnet test Orene.Xaf.Otp.Authenticator.Tests/Orene.Xaf.Otp.Authenticator.Tests.csproj
```

Copy `appsettings.Development.json.example` to `appsettings.Development.json` in the host project
and set a connection string. The sample logs OTP codes instead of sending them
(`DemoOtpCodeSender`) and issues a fixed demo code, so no mail or SMS gateway is needed to try
the flow. Replace both registrations in anything real.

## ⚠️ If you use the authenticator factor

Persist your Data Protection key ring. Every stored TOTP secret is encrypted with it, and the
default ring is derived from the content root and silently regenerated when missing — so a
redeploy to a new path, a container without a mounted volume, or a second instance behind a load
balancer produces keys that cannot decrypt existing enrollments. It surfaces as every enrolled
user being unable to sign in, with nothing in the error pointing at key management.

The host does this in `Startup.ConfigureDataProtection`; see the
[Authenticator README](Orene.Xaf.Otp.Authenticator/README.md) for the details, including why
`TotpDataProtection.Purpose` must never change.

## What this sample focuses on

- Extending XAF security without breaking the built-in authentication flow
- Implementing OTP as a second step, not a replacement
- Packaging XAF functionality so it survives leaving the application it was written in
- Handling Blazor UI customization safely within XAF's constraints
- Solving real-world issues like dialog rendering, tab closing, and layout layering

## License

MIT
