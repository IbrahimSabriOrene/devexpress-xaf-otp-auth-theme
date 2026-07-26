namespace Orene.Xaf.Otp;

/// <summary>
/// Tuning knobs for <see cref="OtpAuthenticationExtensions.UseOtp"/>.
/// </summary>
public sealed class OtpAuthenticationOptions {
    /// <summary>
    /// Shown when the submitted code is rejected, and when a factor fails without supplying
    /// its own message. Deliberately identical for "wrong" and "expired" so the form does not
    /// tell an attacker which one it was.
    /// </summary>
    public string InvalidCodeMessage { get; set; } = "The verification code is invalid or has expired.";

    /// <summary>
    /// Shown when a provider throws. The real exception goes to the log instead — without
    /// that split, causes like a missing table in the current tenant's database are invisible.
    /// </summary>
    public string UnexpectedErrorMessage { get; set; } = "Unable to process OTP verification. Please try again.";

    /// <summary>
    /// Shown when the user's <see cref="IOtpUser.OtpFactorName"/> has no registered provider.
    /// </summary>
    public string UnknownFactorMessage { get; set; } = "The configured second factor is unavailable. Contact your administrator.";

    /// <summary>
    /// Return <see langword="true"/> to let a sign-in through with no second factor.
    /// <para>
    /// The reason this exists rather than being hard-coded: in a multi-tenant application the
    /// host-level sign-in (no tenant resolved) runs against XAF's built-in service DbContext,
    /// which does not know any module's persistent types — so there is no OTP table to consult
    /// and the challenge must be skipped. Wiring that in here would drag a MultiTenancy
    /// dependency into this package for the benefit of applications that mostly do not need it.
    /// </para>
    /// </summary>
    public Func<IServiceProvider, IOtpUser, bool>? SkipChallenge { get; set; }
}
