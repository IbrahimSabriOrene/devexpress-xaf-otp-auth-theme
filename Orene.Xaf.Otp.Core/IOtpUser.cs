namespace Orene.Xaf.Otp;

/// <summary>
/// Implemented by the consuming application's user class to opt into second-factor
/// authentication. Deliberately shaped like DevExpress's own capability interfaces
/// (<c>ISecurityUserWithLoginInfo</c>, <c>ISecurityUserLockout</c>): a couple of members
/// bolted onto whatever user type the application already has, rather than a base class.
/// </summary>
public interface IOtpUser {
    /// <summary>
    /// Stable key that OTP storage uses to attribute codes and enrollments to this user.
    /// For a <c>PermissionPolicyUser</c> descendant this is simply <c>ID</c>.
    /// </summary>
    Guid OtpUserId { get; }

    /// <summary>
    /// Which factor to challenge this user with, matched case-insensitively against
    /// <see cref="IOtpFactorProvider.FactorName"/>. Return <see langword="null"/> or an empty
    /// string to let the user sign in with a password alone — that is the correct value for
    /// "no second factor" and for any explicit bypass.
    /// <para>
    /// This is a string rather than an enum on purpose: an enum in this package would have to
    /// be edited (and the package forked) every time an application wanted a factor we had not
    /// thought of. See <see cref="IOtpFactorProvider"/>.
    /// </para>
    /// </summary>
    string? OtpFactorName { get; }
}
