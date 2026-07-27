using System.Security.Cryptography;

namespace Orene.Xaf.Otp.Authenticator.Totp;

public static class RecoveryCodeGenerator {
    // Avoids the characters users most often mistype when reading a code off paper: 0/O and
    // 1/I. L is kept, which keeps the alphabet at 32 symbols.
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int SegmentLength = 5;
    private const int SegmentCount = 2;
    public const int DefaultCodeCount = 10;

    public static IReadOnlyList<string> GenerateBatch(int count = DefaultCodeCount) {
        var codes = new List<string>(count);
        for(int i = 0; i < count; i++) {
            codes.Add(GenerateOne());
        }
        return codes;
    }

    private static string GenerateOne() {
        Span<char> chars = stackalloc char[SegmentLength];
        var segments = new string[SegmentCount];
        for(int s = 0; s < SegmentCount; s++) {
            for(int i = 0; i < SegmentLength; i++) {
                chars[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
            }
            segments[s] = new string(chars);
        }
        return string.Join("-", segments);
    }
}
