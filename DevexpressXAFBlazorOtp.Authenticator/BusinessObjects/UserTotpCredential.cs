using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace DevexpressXAFBlazorOtp.Authenticator.BusinessObjects;

// One confirmed TOTP enrollment per user. UserId is a bare Guid (no navigation property /
// FK to ApplicationUser) by design: ApplicationUser lives in DevexpressXAFBlazorOtp.Module,
// which references this project, so a reference the other way would be circular. This
// mirrors how DevexpressXAFBlazorOtp.Module.BusinessObjects.TwoFactorAuth links to the user.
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
