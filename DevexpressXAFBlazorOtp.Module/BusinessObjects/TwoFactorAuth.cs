using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace DevexpressXAFBlazorOtp.Module.BusinessObjects;

public class TwoFactorAuth {
    [Browsable(false)]
    public virtual Guid ID { get; protected set; }

    [Required]
    public virtual Guid UserId { get; set; }

    [Required]
    [MaxLength(256)]
    public virtual string OtpCode { get; set; }

    public virtual DateTime ExpireDate { get; set; }

    public virtual bool IsUsed { get; set; }

    public virtual DateTime CreatedOnUtc { get; set; } = DateTime.UtcNow;
}
