using System.Security.Cryptography;

namespace DevexpressXAFBlazorOtp.Authenticator.Totp;

public static class TotpSecretGenerator {
    // 160-bit secret, the size RFC 4226 recommends for HMAC-SHA1-based codes.
    private const int SecretSizeBytes = 20;

    public static byte[] Generate() {
        return RandomNumberGenerator.GetBytes(SecretSizeBytes);
    }
}
