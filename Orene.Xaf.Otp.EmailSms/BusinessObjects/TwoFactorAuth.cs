using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Orene.Xaf.Otp.EmailSms.BusinessObjects;

/// <summary>
/// One issued code. <see cref="OtpCode"/> holds a PBKDF2 hash, never the code itself, so a
/// database leak does not hand out live second factors.
/// <para>
/// The table name is pinned with <see cref="TableAttribute"/> — the same thing DevExpress does
/// for <c>PermissionPolicyUserLoginInfo</c> — so that renaming or re-namespacing this class
/// later cannot silently orphan an existing schema. <c>TwoFactorAuths</c> is the name this
/// table already has in the wild; do not change it.
/// </para>
/// </summary>
[Table("TwoFactorAuths")]
public class TwoFactorAuth {
    [Browsable(false)]
    public virtual Guid ID { get; protected set; }

    /// <summary>
    /// The owning user's <see cref="IOtpUser.OtpUserId"/>. A bare Guid rather than a
    /// navigation property: this package cannot reference the consuming application's user
    /// class, and requiring a base class in order to get a foreign key would defeat the point
    /// of <see cref="IOtpUser"/> being a capability interface.
    /// <para>
    /// <b>Index this column.</b> Every sign-in through a delivered-code factor queries by it,
    /// and rows are never pruned, so an unindexed column makes sign-in slower the longer the
    /// application has been running. The index cannot be declared here without giving this
    /// package a hard Entity Framework Core dependency that XPO adopters would inherit, so it
    /// belongs in the consuming application's model configuration:
    /// <code>
    /// modelBuilder.Entity&lt;TwoFactorAuth&gt;(b => b.HasIndex(x => x.UserId));
    /// </code>
    /// </para>
    /// </summary>
    [Required]
    public virtual Guid UserId { get; set; }

    /// <summary>PBKDF2 hash of the issued code, in <c>iterations.salt.key</c> form.</summary>
    [Required]
    [MaxLength(256)]
    public virtual string OtpCode { get; set; } = string.Empty;

    public virtual DateTime ExpireDate { get; set; }

    public virtual bool IsUsed { get; set; }

    public virtual DateTime CreatedOnUtc { get; set; } = DateTime.UtcNow;
}
