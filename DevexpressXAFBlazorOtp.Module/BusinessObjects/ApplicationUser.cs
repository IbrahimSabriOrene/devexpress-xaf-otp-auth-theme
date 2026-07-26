using System.Collections.ObjectModel;
using System.ComponentModel;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Security;
using DevExpress.Persistent.Base;
using DevExpress.Persistent.BaseImpl.EF.PermissionPolicy;
using Orene.Xaf.Otp;

namespace DevexpressXAFBlazorOtp.Module.BusinessObjects;

[DefaultProperty(nameof(UserName))]
public class ApplicationUser : PermissionPolicyUser, ISecurityUserWithLoginInfo, ISecurityUserLockout, IOtpUser {
    public virtual OtpType OtpType { get; set; } = OtpType.NA;

    Guid IOtpUser.OtpUserId => ID;

    // The OTP packages key factors by name rather than by an enum they own, so that adding a
    // factor never means editing them. This application still models the choice as an enum —
    // it is a persisted column with existing rows — and maps it here.
    string? IOtpUser.OtpFactorName => OtpType switch {
        OtpType.Email => OtpFactorNames.Email,
        OtpType.Sms => OtpFactorNames.Sms,
        OtpType.Authenticator => OtpFactorNames.Authenticator,
        // NA and Bypass both mean "password is enough"; a null factor name is how Core
        // is told to skip the second step.
        _ => null
    };

    [Browsable(false)]
    public virtual int AccessFailedCount { get; set; }

    [Browsable(false)]
    public virtual DateTime LockoutEnd { get; set; }

    [Browsable(false)]
    [NonCloneable]
    [DevExpress.ExpressApp.DC.Aggregated]
    public virtual IList<ApplicationUserLoginInfo> UserLogins { get; set; } = new ObservableCollection<ApplicationUserLoginInfo>();

    IEnumerable<ISecurityUserLoginInfo> IOAuthSecurityUser.UserLogins => UserLogins.OfType<ISecurityUserLoginInfo>();

    ISecurityUserLoginInfo ISecurityUserWithLoginInfo.CreateUserLoginInfo(string loginProviderName, string providerUserKey) {
        ApplicationUserLoginInfo result = ((IObjectSpaceLink)this).ObjectSpace.CreateObject<ApplicationUserLoginInfo>();
        result.LoginProviderName = loginProviderName;
        result.ProviderUserKey = providerUserKey;
        result.User = this;
        return result;
    }
}
