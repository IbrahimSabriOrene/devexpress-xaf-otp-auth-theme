namespace Orene.Xaf.Otp;

/// <summary>
/// One second-factor mechanism — email, SMS, an authenticator app, a push notification.
/// Register implementations in DI; <see cref="OtpAuthenticationExtensions.UseOtp"/> resolves
/// them all and dispatches on <see cref="IOtpUser.OtpFactorName"/>.
/// <para>
/// A registry rather than a switch over an enum, so that adding a factor is something an
/// application does in its own assembly instead of a change to this package.
/// </para>
/// </summary>
public interface IOtpFactorProvider {
    /// <summary>
    /// Matched case-insensitively against <see cref="IOtpUser.OtpFactorName"/>.
    /// </summary>
    string FactorName { get; }

    /// <summary>
    /// Called on the first submit, once the password has been accepted. Send the code, or
    /// verify that the user is enrolled. Returning <see cref="OtpChallengeResult.Fail"/>
    /// aborts the sign-in and shows the message.
    /// </summary>
    OtpChallengeResult BeginChallenge(OtpFactorContext context);

    /// <summary>
    /// Called on the second submit with whatever the user typed. Implementations are
    /// responsible for single-use semantics and replay protection.
    /// </summary>
    OtpVerificationResult VerifyCode(OtpFactorContext context, string? code);
}
