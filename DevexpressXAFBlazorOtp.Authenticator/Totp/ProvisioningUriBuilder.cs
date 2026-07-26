namespace DevexpressXAFBlazorOtp.Authenticator.Totp;

// Builds the otpauth:// URI understood by Google Authenticator, Microsoft Authenticator, etc.
// Format: https://github.com/google/google-authenticator/wiki/Key-Uri-Format
public static class ProvisioningUriBuilder {
    public static string Build(
            string issuer,
            string account,
            byte[] secret,
            int digits = TotpGenerator.DefaultDigits,
            int period = TotpGenerator.DefaultTimeStepSeconds) {
        ArgumentException.ThrowIfNullOrWhiteSpace(issuer);
        ArgumentException.ThrowIfNullOrWhiteSpace(account);
        ArgumentNullException.ThrowIfNull(secret);

        string label = $"{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(account)}";
        string secretBase32 = Base32.Encode(secret);

        return $"otpauth://totp/{label}?secret={secretBase32}&issuer={Uri.EscapeDataString(issuer)}&algorithm=SHA1&digits={digits}&period={period}";
    }
}
