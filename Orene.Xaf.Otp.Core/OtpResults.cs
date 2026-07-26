namespace Orene.Xaf.Otp;

/// <summary>
/// Outcome of <see cref="IOtpFactorProvider.BeginChallenge"/>.
/// </summary>
public readonly record struct OtpChallengeResult(bool IsChallengeIssued, string? ErrorMessage) {
    /// <summary>The code was sent (or the user is enrolled); prompt for it.</summary>
    public static OtpChallengeResult Issued() => new(true, null);

    /// <summary>
    /// The challenge could not be issued — not enrolled, no phone number on file, the
    /// provider is down. <paramref name="message"/> is shown to the user, so keep it free of
    /// internals.
    /// </summary>
    public static OtpChallengeResult Fail(string message) => new(false, message);
}

/// <summary>
/// Outcome of <see cref="IOtpFactorProvider.VerifyCode"/>.
/// </summary>
public readonly record struct OtpVerificationResult(bool IsVerified, string? ErrorMessage) {
    /// <summary>The code was correct and has been consumed.</summary>
    public static OtpVerificationResult Success() => new(true, null);

    /// <summary>The code was wrong, expired, or already used.</summary>
    public static OtpVerificationResult Fail(string message) => new(false, message);
}
