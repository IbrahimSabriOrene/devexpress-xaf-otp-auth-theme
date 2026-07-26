using System.ComponentModel;
using DevExpress.ExpressApp.DC;
using DevExpress.ExpressApp.Model;
using DevExpress.Persistent.Base;

namespace DevexpressXAFBlazorOtp.Authenticator.NonPersistentObjects;

// Transient wizard object backing the "Set Up Authenticator App" popup: holds the freshly
// generated QR code / manual entry key, and collects the verification code the user types
// back in. Nothing here is persisted directly - the controller that shows this object turns
// a successful verification into a UserTotpCredential.
//
// Captions are written as instructions rather than field names: this popup is a two-step
// task (register the secret, then prove the app works), not a data-entry form.
[DomainComponent]
[DisplayName("Set Up Authenticator App")]
public class AuthenticatorEnrollment {
    // Surrogate key for the non-persistent object space. Never shown: a raw GUID is noise
    // in a wizard popup.
    [Browsable(false)]
    public Guid ID { get; set; } = Guid.NewGuid();

    [ImageEditor(DetailViewImageEditorMode = ImageEditorMode.PictureEdit)]
    [ModelDefault("AllowEdit", "false")]
    [DisplayName("Scan this code with your authenticator app")]
    public byte[] QrCodeImage { get; set; } = Array.Empty<byte>();

    [ModelDefault("AllowEdit", "false")]
    [DisplayName("Or enter this key manually")]
    [ToolTip("Type this key into your authenticator app if you can't scan the QR code.")]
    public string ManualEntryKey { get; set; } = string.Empty;

    [DisplayName("Then enter the 6-digit code to confirm")]
    [ToolTip("Enter the 6-digit code currently shown in your authenticator app.")]
    public string VerificationCode { get; set; } = string.Empty;

    // Base32-encoded secret, carried through the popup so the controller can validate the
    // code the user enters. Never shown to the user under this name (ManualEntryKey holds
    // the same value for display).
    [Browsable(false)]
    public string PendingSecretBase32 { get; set; } = string.Empty;
}
