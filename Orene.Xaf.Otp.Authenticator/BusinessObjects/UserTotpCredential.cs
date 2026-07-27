using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Orene.Xaf.Otp.Authenticator.BusinessObjects;

// One confirmed TOTP enrollment per user. UserId is a bare Guid (no navigation property /
// FK to the user class) by design: this package cannot reference the consuming application's
// user type, and requiring a base class in order to get a foreign key would defeat the point
// of IOtpUser being a capability interface. Same shape as Orene.Xaf.Otp.EmailSms.TwoFactorAuth.
//
// The table name is pinned so that the package rename this type went through (it shipped as
// DevexpressXAFBlazorOtp.Authenticator) cannot orphan an existing schema. EF Core would
// otherwise take the name from whatever the host calls its DbSet property.
[Table("UserTotpCredentials")]
public class UserTotpCredential {
    [Browsable(false)]
    public virtual Guid ID { get; protected set; }

    [Required]
    public virtual Guid UserId { get; set; }

    // TOTP secret, protected via ASP.NET Core Data Protection (IDataProtector) before storage.
    [Required]
    [MaxLength(512)]
    public virtual string EncryptedSecret { get; set; } = string.Empty;

    // False until the user proves possession of the device by submitting one valid code
    // right after scanning the QR code.
    public virtual bool IsConfirmed { get; set; }

    public virtual DateTime CreatedOnUtc { get; set; } = DateTime.UtcNow;

    // The last TOTP time-step accepted for this credential; rejects replay of a code within
    // its still-valid window.
    public virtual DateTime? LastUsedStepUtc { get; set; }
}
