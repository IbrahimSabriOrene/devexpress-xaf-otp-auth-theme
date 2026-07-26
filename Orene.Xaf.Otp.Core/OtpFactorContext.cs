namespace Orene.Xaf.Otp;

/// <summary>
/// Everything a factor provider is given about the sign-in attempt in progress.
/// </summary>
public sealed class OtpFactorContext {
    public OtpFactorContext(IServiceProvider serviceProvider, IOtpUser user, string userName) {
        ServiceProvider = serviceProvider;
        User = user;
        UserName = userName;
    }

    /// <summary>
    /// The request's service provider. Providers resolve what they need from here —
    /// typically <c>INonSecuredObjectSpaceFactory</c>, because at this point in the sign-in
    /// the user is not yet authenticated and the secured object space would deny access to
    /// the very rows the check depends on.
    /// </summary>
    public IServiceProvider ServiceProvider { get; }

    /// <summary>The user being authenticated.</summary>
    public IOtpUser User { get; }

    /// <summary>Convenience accessor for <c>User.OtpUserId</c>.</summary>
    public Guid UserId => User.OtpUserId;

    /// <summary>Used only for error messages and log lines.</summary>
    public string UserName { get; }
}
