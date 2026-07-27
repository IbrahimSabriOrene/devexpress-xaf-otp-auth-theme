using System.Security.Cryptography;
using System.Text;

namespace Orene.Xaf.Otp;

/// <summary>
/// PBKDF2 hashing for anything a user types back to prove possession — a delivered code, a
/// recovery code. Codes are never stored in the clear, so a database leak does not hand out
/// live second factors.
/// <para>
/// The encoded form is <c>iterations.salt.key</c>, so the work factor travels with the hash:
/// raising <see cref="Iterations"/> later leaves every previously stored value verifiable.
/// </para>
/// </summary>
public static class OtpSecretHasher {
    private const int SaltSize = 16;
    private const int KeySize = 32;

    /// <summary>
    /// Work factor applied to newly created hashes. Existing hashes carry their own, so this
    /// can be raised without a migration.
    /// </summary>
    public const int Iterations = 100_000;

    /// <summary>
    /// Hashes <paramref name="value"/> with a fresh random salt. Never returns the same string
    /// twice for the same input.
    /// </summary>
    public static string Hash(string value) {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        Span<byte> salt = stackalloc byte[SaltSize];
        RandomNumberGenerator.Fill(salt);

        var key = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(Normalize(value)),
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            KeySize);

        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(key)}";
    }

    /// <summary>
    /// Constant-time check of <paramref name="value"/> against a hash produced by
    /// <see cref="Hash"/>. Returns <see langword="false"/> rather than throwing for null,
    /// empty, or structurally invalid input, because every one of those is reached by a user
    /// submitting something wrong rather than by a programming error.
    /// </summary>
    public static bool Verify(string? value, string? hashedValue) {
        if(string.IsNullOrWhiteSpace(value) || string.IsNullOrWhiteSpace(hashedValue)) {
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
            Encoding.UTF8.GetBytes(Normalize(value)),
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            expectedKey.Length);

        return CryptographicOperations.FixedTimeEquals(actualKey, expectedKey);
    }

    /// <summary>
    /// Applied on both sides, so it cannot make a hash and its check disagree.
    /// <para>
    /// Recovery codes are read off paper and retyped, so case and stray whitespace have to be
    /// forgiven. Delivered codes are digits, for which this is the identity function — which is
    /// why one shared scheme serves both factors instead of two near-copies of it. A custom
    /// <c>IOtpCodeGenerator</c> emitting letters would make delivered codes case-insensitive
    /// too; that costs a little entropy and is the reason the built-in generator emits digits.
    /// </para>
    /// </summary>
    private static string Normalize(string value) => value.Trim().ToUpperInvariant();
}
