namespace Orene.Xaf.Otp.EmailSms;

/// <summary>
/// Configuration for the delivered-code factor.
/// </summary>
public sealed class OtpEmailSmsOptions {
    /// <summary>
    /// Number of digits in a generated code. Ignored if a custom
    /// <see cref="IOtpCodeGenerator"/> is registered.
    /// </summary>
    public int CodeLength { get; set; } = 5;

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
