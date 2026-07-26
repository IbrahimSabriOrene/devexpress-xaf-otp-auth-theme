using System.ComponentModel;
using DevExpress.ExpressApp.DC;
using DevExpress.Persistent.Base;

namespace DevexpressXAFBlazorOtp.Authenticator.NonPersistentObjects;

// Shown once, immediately after a successful enrollment, to let the user save their
// one-time recovery codes. The codes themselves are never persisted in plain text - only
// their hashes are (see UserTotpRecoveryCode).
[DomainComponent]
[DisplayName("Save Your Recovery Codes")]
public class AuthenticatorRecoveryCodesDisplay {
    public Guid ID { get; set; } = Guid.NewGuid();

    [ToolTip("Store these codes somewhere safe. Each can be used once instead of a code from your authenticator app.")]
    public string RecoveryCodesText { get; set; } = string.Empty;
}
