namespace Orene.Xaf.Otp.EmailSms;

/// <summary>
/// Configuration for the delivered-code factor.
/// </summary>
public sealed class OtpEmailSmsOptions {
    /// <summary>
    /// Number of digits in a generated code. Ignored if a custom
    /// <see cref="IOtpCodeGenerator"/> is registered.
    /// <para>
    /// Six is the length RFC 4226 specifies and what users expect from every other second
    /// factor they own. Each digit dropped divides the guessing space by ten, which matters
    /// because a code stays valid for <see cref="Lifetime"/> regardless of how many sign-ins
    /// are attempted against it.
    /// </para>
    /// </summary>
    public int CodeLength { get; set; } = 6;

    /// <summary>How long an issued code stays valid.</summary>
    public TimeSpan Lifetime { get; set; } = TimeSpan.FromMinutes(2);

    /// <summary>
    /// When true (the default), a still-valid unused code is re-used instead of issuing and
    /// sending a new one. This is what stops a user who reloads the logon page from
    /// invalidating the code already sitting in their inbox.
    /// </summary>
    public bool ReuseActiveCode { get; set; } = true;

    /// <summary>Shown when delivery throws.</summary>
    public string DeliveryFailedMessage { get; set; } = "Could not send the verification code. Please try again.";
}
