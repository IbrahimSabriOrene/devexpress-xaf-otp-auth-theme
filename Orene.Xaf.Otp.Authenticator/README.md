# Orene.Xaf.Otp.Authenticator

Authenticator-app second factor for DevExpress XAF — TOTP (RFC 6238) codes from Google
Authenticator, Microsoft Authenticator, 1Password, Aegis, or anything else that reads an
`otpauth://` QR code. Ships one-time recovery codes too.

Built on [`Orene.Xaf.Otp.Core`](../Orene.Xaf.Otp.Core), which owns the two-step logon view and
the factor registry. For codes delivered by email or SMS instead, see
[`Orene.Xaf.Otp.EmailSms`](../Orene.Xaf.Otp.EmailSms/README.md) — the two can be installed side
by side and chosen per user.

## What it does

Unlike a delivered code there is nothing to send. The challenge step only confirms the user
completed enrollment; the verify step checks the code they read off their phone.

- Secrets are 160-bit, stored encrypted under ASP.NET Core **Data Protection** — never in the clear.
- HMAC-SHA1, 30-second step, 6 digits, ±1 step of drift tolerance for clock skew.
- **Replay protection:** a code already spent is refused even while its time window is still open.
- Ten one-time recovery codes, stored as PBKDF2 hashes, usable in place of a TOTP code.
- QR codes render through DevExpress's own barcode engine — no third-party QR dependency.

## Install

```bash
dotnet add package Orene.Xaf.Otp.Authenticator
```

## ⚠️ Read this first: Data Protection keys

Every stored TOTP secret is encrypted with your application's Data Protection key ring. The
default key ring is derived from the content root and silently regenerated when it can't be
found. A container without a mounted volume, a redeploy to a new path, or a second instance
behind a load balancer therefore gets keys that **cannot decrypt what the last one wrote** — and
it surfaces as every enrolled user being unable to sign in, with nothing in the error pointing at
key management.

Persist the key ring, and set the application name (it is mixed into key derivation and also
defaults to the content root path):

```csharp
services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(keyRingPath))
    .SetApplicationName("MyApplication");
```

Use a shared store — `PersistKeysToDbContext`, blob storage, or a vault — as soon as instances
stop sharing a filesystem. Add the key directory to `.gitignore`.

For the same reason, **never change `TotpDataProtection.Purpose`**. It is stored-data format, not
an identifier: changing it makes every existing enrollment permanently undecryptable. It is a
literal rather than `typeof(...).FullName` precisely so class renames and package renames can't
touch it.

## Setup

### 1. Let your user class carry a factor

```csharp
using Orene.Xaf.Otp;

public class ApplicationUser : PermissionPolicyUser, IOtpUser {
    public virtual OtpType OtpType { get; set; } = OtpType.NA;

    Guid IOtpUser.OtpUserId => ID;

    // Return null or empty for "password alone is enough".
    string? IOtpUser.OtpFactorName =>
        OtpType == OtpType.Authenticator ? OtpFactorNames.Authenticator : null;
}
```

`IOtpUser` is a capability interface in the style of DevExpress's own
`ISecurityUserWithLoginInfo` — bolt it onto whatever user type you already have.

### 2. Add the module

```csharp
RequiredModuleTypes.Add(typeof(Orene.Xaf.Otp.Authenticator.AuthenticatorModule));
```

Exports the two entities plus the two non-persistent enrollment objects, and pulls in
`OtpModule`, which registers the logon controller.

### 3. Expose the tables on your DbContext

```csharp
public DbSet<UserTotpCredential> UserTotpCredentials { get; set; }
public DbSet<UserTotpRecoveryCode> UserTotpRecoveryCodes { get; set; }

protected override void OnModelCreating(ModelBuilder modelBuilder) {
    // One enrollment per user.
    modelBuilder.Entity<UserTotpCredential>(b => b.HasIndex(x => x.UserId).IsUnique());
    // Not unique: a user holds ten codes.
    modelBuilder.Entity<UserTotpRecoveryCode>(b => b.HasIndex(x => x.UserId));
}
```

Both table names are pinned with `[Table]`, so a rename can't orphan an existing schema.

### 4. Turn on two-step authentication and register the factor

```csharp
builder.Security
    .UseIntegratedMode(options => { /* ... */ })
    .AddPasswordAuthentication(options => {
        options.IsSupportChangePassword = true;
        options.UseOtp();
    });

services.AddSingleton<IOtpFactorProvider, AuthenticatorOtpFactorProvider>();
```

### 5. Don't show "logon failed" on step one

Issuing a challenge blocks the submit on purpose. Tell your application that isn't a failure:

```csharp
protected override bool OnLogonFailed(object logonParameters, Exception e) {
    if(logonParameters is OtpLogonParameters { IsOtpStep: true }) {
        return true;
    }
    return base.OnLogonFailed(logonParameters, e);
}
```

## You supply the enrollment UI

This package deliberately stops short of the enrollment screen: binding an enrollment to a user
means touching your user class, which the package can't reference. It gives you every piece —
`TotpSecretGenerator`, `Base32`, `ProvisioningUriBuilder`, `QrCodeImageRenderer`,
`TotpGenerator`, `RecoveryCodeGenerator`, and the two non-persistent view objects.

A working reference implementation lives in this repository at
`DevexpressXAFBlazorOtp.Module/Controllers/AuthenticatorEnrollmentController.cs`.

The flow, when you build your own:

1. **Show the QR.** Generate a secret, build the provisioning URI, render it, and stash the
   Base32 secret on the popup object — nothing is persisted yet.

   ```csharp
   var secret = TotpSecretGenerator.Generate();
   var uri = ProvisioningUriBuilder.Build("MyApplication", user.UserName, secret);
   enrollment.QrCodeImage = QrCodeImageRenderer.RenderPng(uri);
   enrollment.ManualEntryKey = Base32.Encode(secret);
   ```

2. **Prove possession.** Only persist once the user submits a code that validates against the
   pending secret — an unconfirmed enrollment is how you lock someone out of their own account.

   ```csharp
   var validation = TotpGenerator.ValidateCode(secret, typedCode, DateTimeOffset.UtcNow);
   if(!validation.IsValid) { /* reject, do not save */ }
   ```

3. **Store the secret encrypted**, with the same purpose the verification path uses:

   ```csharp
   var protector = dataProtectionProvider.CreateProtector(TotpDataProtection.Purpose);
   credential.EncryptedSecret = protector.Protect(secretBase32);
   credential.IsConfirmed = true;
   ```

4. **Issue recovery codes** and show them exactly once — only hashes reach the database:

   ```csharp
   foreach(var code in RecoveryCodeGenerator.GenerateBatch()) {
       recoveryCode.CodeHash = OtpSecretHasher.Hash(code);
   }
   ```

Two things worth copying from the reference implementation:

- **Make enrollment self-service.** A user Detail View is reachable by any administrator, so
  without an explicit check an administrator can bind a secret they control to somebody else's
  account and read that account's recovery codes off the confirmation popup. Check on execute,
  not only on action `Active` — `Active` decides what the UI offers, it doesn't police what
  arrives. Keep *disabling* open to administrators; it's the only way back for a user who has
  lost both device and codes.
- **Offer regeneration.** Codes are one-shot; a user who burns all ten has no path back
  otherwise.

### Permissions

Under a `DenyAllByDefault` role, self-service enrollment fails silently — the secured Object
Space simply refuses the writes. Grant `Create` at type level (an object rule can't scope a row
that doesn't exist yet) and scope everything else to the signed-in user's own rows:

```csharp
role.AddTypePermissionsRecursively<UserTotpCredential>(SecurityOperations.Create, SecurityPermissionState.Allow);
role.AddObjectPermissionFromLambda<UserTotpCredential>(
    SecurityOperations.CRUDAccess,
    c => c.UserId == (Guid)CurrentUserIdOperator.CurrentUserId(),
    SecurityPermissionState.Allow);
// …and the same pair for UserTotpRecoveryCode.
```

## Recovery codes

Ten codes, two five-character groups (`ABCDE-FGHJK`), from a 32-symbol alphabet with `0`, `1`,
`O` and `I` removed — the pairs that actually get mistyped off a printed sheet.

Verification is case- and whitespace-insensitive. A submitted value that *looks* like a TOTP code
(six digits) skips the recovery lookup entirely, because that lookup costs one PBKDF2 verification
per stored code — without the check, every mistyped TOTP code would buy ten times 100,000
iterations of free CPU load. The generator's alphabet guarantees a recovery code can never be six
digits, and a test pins that.

## Lockout

XAF charges a failed-access attempt for any validation error raised from `OnUserValidated`, and
that counter has no time decay. Core clears it on every failure the user is not responsible for —
step one completing normally, a user marked as using a factor they never enrolled in — so
abandoned sign-ins can't accumulate. Only a genuinely wrong code counts toward lockout.

## License

MIT
