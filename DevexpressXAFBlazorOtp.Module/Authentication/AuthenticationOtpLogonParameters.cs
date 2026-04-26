using System.ComponentModel;
using System.Runtime.Serialization;
using DevExpress.ExpressApp.ConditionalAppearance;
using DevExpress.ExpressApp.DC;
using DevExpress.ExpressApp.Editors;
using DevExpress.ExpressApp.Security;

namespace DevexpressXAFBlazorOtp.Module.Authentication;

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
public class AuthenticationOtpLogonParameters : AuthenticationStandardLogonParameters {
    private string otpCode;
    private string cachedPassword;

    [DataMember]
    [PasswordPropertyText(true)]
    public string OtpCode {
        get => otpCode;
        set => otpCode = value;
    }

    [Browsable(false)]
    [DataMember]
    public bool IsOtpStep { get; set; }

    [Browsable(false)]
    [DataMember]
    public string CachedPassword {
        get => cachedPassword;
        set => cachedPassword = value;
    }
}
