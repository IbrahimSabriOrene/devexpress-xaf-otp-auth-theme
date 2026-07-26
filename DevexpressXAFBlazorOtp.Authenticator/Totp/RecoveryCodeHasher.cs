using System.Security.Cryptography;
using System.Text;

namespace DevexpressXAFBlazorOtp.Authenticator.Totp;

// Mirrors DevexpressXAFBlazorOtp.Module.Utilities.OtpHashHelper's PBKDF2 approach.
// Duplicated here (rather than referenced) because Module depends on this project, not
// the other way around, and this project must stay standalone.
public static class RecoveryCodeHasher {
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 100_000;

    public static string Hash(string code) {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        Span<byte> salt = stackalloc byte[SaltSize];
        RandomNumberGenerator.Fill(salt);

        var key = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(Normalize(code)),
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            KeySize);

        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(key)}";
    }

    public static bool Verify(string? code, string? hashedValue) {
        if(string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(hashedValue)) {
            return false;
        }

        var parts = hashedValue.Split('.', 3, StringSplitOptions.RemoveEmptyEntries);
        if(parts.Length != 3 || !int.TryParse(parts[0], out var iterations)) {
            return false;
        }

        byte[] salt;
        byte[] expectedKey;
        try {
            salt = Convert.FromBase64String(parts[1]);
            expectedKey = Convert.FromBase64String(parts[2]);
        }
        catch {
            return false;
        }

        var actualKey = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(Normalize(code)),
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            expectedKey.Length);

        return CryptographicOperations.FixedTimeEquals(actualKey, expectedKey);
    }

    private static string Normalize(string code) => code.Trim().ToUpperInvariant();
}
