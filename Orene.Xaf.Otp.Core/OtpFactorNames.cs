namespace Orene.Xaf.Otp;

/// <summary>
/// Names of the factors shipped in this family of packages. These are only constants —
/// nothing validates against them, and an application is free to register a provider under
/// any name it likes.
/// </summary>
public static class OtpFactorNames {
    public const string Email = "Email";
    public const string Sms = "Sms";
    public const string Authenticator = "Authenticator";
}
