using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Orene.Xaf.Otp.Authenticator.BusinessObjects;

// One-time backup codes for a user's TOTP enrollment, issued at confirmation time and
// re-issuable afterwards. Linked to the user (not to UserTotpCredential) via a bare UserId,
// same rationale as UserTotpCredential.UserId. Table name pinned for the same reason too.
[Table("UserTotpRecoveryCodes")]
public class UserTotpRecoveryCode {
    [Browsable(false)]
    public virtual Guid ID { get; protected set; }

    [Required]
    public virtual Guid UserId { get; set; }

    [Required]
    [MaxLength(256)]
    public virtual string CodeHash { get; set; } = string.Empty;

    public virtual bool IsUsed { get; set; }

    public virtual DateTime? UsedOnUtc { get; set; }

    public virtual DateTime CreatedOnUtc { get; set; } = DateTime.UtcNow;
}
