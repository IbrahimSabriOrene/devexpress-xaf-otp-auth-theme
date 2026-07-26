using System.ComponentModel;
using System.Runtime.Serialization;
using DevExpress.ExpressApp.ConditionalAppearance;
using DevExpress.ExpressApp.DC;
using DevExpress.ExpressApp.Editors;
using DevExpress.ExpressApp.Security;

namespace Orene.Xaf.Otp;

/// <summary>
/// Logon parameters with a second step. The same detail view serves both steps and swaps its
/// editors via Conditional Appearance, which is why <see cref="IsOtpStep"/> exists as a
/// property rather than as two separate views.
/// </summary>
[DataContract]
[DomainComponent]
[DisplayName("Log In")]
[Appearance(
    "OtpLogon_HideUserName",
    TargetItems = nameof(UserName),
    Criteria = nameof(IsOtpStep),
    Visibility = ViewItemVisibility.Hide)]
[Appearance(
    "OtpLogon_HidePassword",
    TargetItems = nameof(Password),
    Criteria = nameof(IsOtpStep),
    Visibility = ViewItemVisibility.Hide)]
[Appearance(
    "OtpLogon_HideOtpCode",
    TargetItems = nameof(OtpCode),
    Criteria = "Not IsOtpStep",
    Visibility = ViewItemVisibility.Hide)]
public class OtpLogonParameters : AuthenticationStandardLogonParameters {
    [DataMember]
    [PasswordPropertyText(true)]
    public string? OtpCode { get; set; }

    /// <summary>
    /// False while collecting the password, true while collecting the code.
    /// </summary>
    [Browsable(false)]
    [DataMember]
    public bool IsOtpStep { get; set; }

    /// <summary>
    /// XAF re-validates the password on the second submit, but the password editor is hidden
    /// by then and posts back empty. Stash it here on the first pass so
    /// <see cref="OtpLogonController"/> can put it back before the second one.
    /// </summary>
    [Browsable(false)]
    [DataMember]
    public string? CachedPassword { get; set; }
}
