# Orene.Xaf.Otp.EmailSms

Delivered-code second factor for DevExpress XAF — a short numeric code sent over email, SMS, or
anything else you can push a message through.

Built on [`Orene.Xaf.Otp.Core`](../Orene.Xaf.Otp.Core), which owns the two-step logon view and
the factor registry. For an authenticator-app factor instead, see
[`Orene.Xaf.Otp.Authenticator`](../Orene.Xaf.Otp.Authenticator/README.md) — the two can be
installed side by side and chosen per user.

## What it does

On the first submit, once XAF has accepted the password, the factor issues a code, stores only a
PBKDF2 hash of it, and hands the plaintext to your sender. The logon view comes back asking for
the code. On the second submit the code is checked, marked used, and the sign-in completes.

- Codes are **never stored in the clear** — a database leak yields no live second factors.
- Issuing a new code retires every outstanding one, so only the newest can be redeemed.
- A still-valid code is reused rather than reissued (`ReuseActiveCode`), so reloading the logon
  page doesn't invalidate the code already sitting in the user's inbox.
- If delivery throws, the committed code is burned immediately rather than left live-but-unsent.

## Install

```bash
dotnet add package Orene.Xaf.Otp.EmailSms
```

## Setup

### 1. Let your user class carry a factor

```csharp
using Orene.Xaf.Otp;

public class ApplicationUser : PermissionPolicyUser, IOtpUser {
    public virtual OtpType OtpType { get; set; } = OtpType.NA;

    Guid IOtpUser.OtpUserId => ID;

    // Return null or empty for "password alone is enough".
    string? IOtpUser.OtpFactorName => OtpType switch {
        OtpType.Email => OtpFactorNames.Email,
        OtpType.Sms => OtpFactorNames.Sms,
        _ => null
    };
}
```

`IOtpUser` is a capability interface in the style of DevExpress's own `ISecurityUserWithLoginInfo`
— bolt it onto whatever user type you already have, no base class required. The factor name is a
`string` on purpose: adding a factor never means editing (or forking) this package.

### 2. Add the module

```csharp
RequiredModuleTypes.Add(typeof(Orene.Xaf.Otp.EmailSms.OtpEmailSmsModule));
```

This exports `TwoFactorAuth` and pulls in `OtpModule`, which registers the logon controller.

### 3. Expose the table on your DbContext

XAF's module list doesn't build the EF Core model — your context does.

```csharp
public DbSet<TwoFactorAuth> TwoFactorAuths { get; set; }

protected override void OnModelCreating(ModelBuilder modelBuilder) {
    // Queried by UserId on every sign-in, and rows are never pruned.
    modelBuilder.Entity<TwoFactorAuth>(b => b.HasIndex(x => x.UserId));
}
```

The table name is pinned to `TwoFactorAuths` with `[Table]`, so renaming or re-namespacing the
type later cannot orphan an existing schema.

### 4. Turn on two-step authentication

```csharp
builder.Security
    .UseIntegratedMode(options => { /* ... */ })
    .AddPasswordAuthentication(options => {
        options.IsSupportChangePassword = true;
        options.UseOtp();
    });
```

### 5. Register the channels and a sender

```csharp
services.AddOtpDeliveredCodeFactor(OtpFactorNames.Email);
services.AddOtpDeliveredCodeFactor(OtpFactorNames.Sms, options => options.Lifetime = TimeSpan.FromMinutes(5));

services.AddSingleton<IOtpCodeSender, MyCodeSender>();
```

Call `AddOtpDeliveredCodeFactor` once per channel. Options are registered **named after the
factor**, so configuring a 5-minute lifetime for SMS above leaves Email on its own default —
with unnamed options every channel would share one object and the last call would win.

Without an `IOtpCodeSender` the factor throws rather than issuing a challenge it cannot deliver.

### 6. Don't show "logon failed" on step one

Issuing a challenge blocks the submit on purpose. Tell your application that isn't a failure:

```csharp
protected override bool OnLogonFailed(object logonParameters, Exception e) {
    if(logonParameters is OtpLogonParameters { IsOtpStep: true }) {
        return true;
    }
    return base.OnLogonFailed(logonParameters, e);
}
```

## Writing a sender

```csharp
public sealed class MyCodeSender : IOtpCodeSender {
    public void Send(OtpCodeDeliveryContext context) {
        var user = (ApplicationUser)context.User;
        if(context.FactorName == OtpFactorNames.Sms) {
            sms.Send(user.PhoneNumber, $"Your code is {context.Code}. It expires at {context.ExpiresOnUtc:HH:mm} UTC.");
        }
        else {
            mail.Send(user.Email, "Your verification code", context.Code);
        }
    }
}
```

`OtpCodeDeliveryContext` is the only place the plaintext code exists. It carries
`ServiceProvider`, `User`, `UserName`, `FactorName`, `Code` and `ExpiresOnUtc`.

**`Send` is synchronous by design.** XAF's `OnUserValidated` callback is synchronous, and
blocking on a `Task` inside it is how you get a deadlock under load. If your gateway is slow,
hand off to a queue — this method only has to accept the message. Throwing is a legitimate way to
report failure: the caller logs the exception and shows the user a generic message.

## Options

Per channel, via `AddOtpDeliveredCodeFactor(name, options => …)`:

| Option | Default | Notes |
|---|---|---|
| `CodeLength` | `6` | RFC 4226's length, and what users expect. Each digit dropped divides the guessing space by ten. Ignored if you register a custom `IOtpCodeGenerator`. |
| `Lifetime` | `2 minutes` | How long an issued code stays valid. |
| `ReuseActiveCode` | `true` | Reuse a still-valid unused code instead of issuing and sending a new one. |
| `DeliveryFailedMessage` | *"Could not send…"* | Shown when the sender throws. |

Global options on `UseOtp(otp => …)`: `InvalidCodeMessage`, `UnexpectedErrorMessage`,
`UnknownFactorMessage`, and `SkipChallenge` — a predicate for letting a sign-in through with no
second factor, which exists mainly for multi-tenant hosts where the host-level sign-in runs
against a DbContext that has no OTP table.

## Custom code generator

Optional. Replace it mainly so demos and integration tests can pin a known value:

```csharp
services.AddSingleton<IOtpCodeGenerator, FixedCodeGenerator>();
```

Default is `RandomDigitsOtpCodeGenerator`, seeded from `RandomNumberGenerator`. Note that codes
are normalized (trimmed, upper-cased) before hashing — that is the identity function on digits,
so a generator that emits letters makes its codes case-insensitive and gives up a little entropy.

## Lockout

XAF charges a failed-access attempt for any validation error raised from `OnUserValidated`, and
that counter has no time decay. Core clears it on every failure the user is not responsible for —
step one completing normally, a gateway outage, a missing registration — so abandoned sign-ins
can't accumulate. Only a genuinely wrong code counts toward lockout.

## License

MIT
