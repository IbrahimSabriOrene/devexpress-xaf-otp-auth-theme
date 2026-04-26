# DevExpress XAF Blazor OTP + Custom Theme Sample

This repository demonstrates a production-style two-step OTP (2FA) authentication flow implemented in a DevExpress XAF Blazor application, combined with a custom glass-style UI theme and Blazor-specific infrastructure fixes.

The solution extends standard XAF authentication by introducing an OTP verification step without replacing the default login mechanism. It also showcases how to safely customize the XAF Blazor UI (templates, styling, dialogs) without breaking framework behavior.

## Key Features

- Two-step authentication (OTP / 2FA) integrated into standard XAF login flow
- Custom logon parameters & controller logic (no custom login page required)
- Secure OTP handling (hashed, expirable, single-use)
- Custom glass-style UI theme (frame templates + scoped CSS)
- Proper DevExpress Blazor dialog integration (DxDialogProvider + Router fix)
- Tabbed MDI + UI interaction fixes (z-index, pointer events, overlays)
- Multi-database support (PostgreSQL default, optional SQL Server)

## Tech Stack

- .NET 8 / EF Core 8
- DevExpress XAF Blazor (v25.x)
- PostgreSQL (default) / SQL Server (optional)

## What This Sample Focuses On

- Extending XAF Security without breaking built-in authentication flow
- Implementing OTP as a second step, not a replacement
- Handling Blazor UI customization safely within XAF constraints
- Solving real-world issues like dialog rendering, tab closing, and layout layering
