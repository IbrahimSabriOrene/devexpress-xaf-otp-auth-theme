using System.Security.Cryptography;
using System.Text;

namespace Orene.Xaf.Otp.EmailSms;

/// <summary>
/// PBKDF2 hashing for issued codes, in <c>iterations.salt.key</c> form so that the work factor
/// travels with the hash and can be raised later without invalidating stored values.
/// </summary>
public static class OtpHashHelper {
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 100_000;

    public static string Hash(string otp) {
        ArgumentException.ThrowIfNullOrWhiteSpace(otp);

        Span<byte> salt = stackalloc byte[SaltSize];
        RandomNumberGenerator.Fill(salt);

        var key = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(otp),
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            KeySize);

        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(key)}";
    }

    public static bool Verify(string? otp, string? hashedValue) {
        if(string.IsNullOrWhiteSpace(otp) || string.IsNullOrWhiteSpace(hashedValue)) {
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
        catch(FormatException) {
            return false;
        }

        var actualKey = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(otp),
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            expectedKey.Length);

        return CryptographicOperations.FixedTimeEquals(actualKey, expectedKey);
    }
}
