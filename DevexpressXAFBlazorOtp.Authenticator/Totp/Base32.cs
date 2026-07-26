using System.Text;

namespace DevexpressXAFBlazorOtp.Authenticator.Totp;

// RFC 4648 Base32 (no padding on output). Authenticator apps expect the shared
// secret in Base32 for the otpauth:// URI and for manual entry.
public static class Base32 {
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static string Encode(byte[] data) {
        ArgumentNullException.ThrowIfNull(data);
        if(data.Length == 0) {
            return string.Empty;
        }

        var result = new StringBuilder((data.Length * 8 + 4) / 5);
        int bitBuffer = 0;
        int bitsInBuffer = 0;

        foreach(byte b in data) {
            bitBuffer = (bitBuffer << 8) | b;
            bitsInBuffer += 8;
            while(bitsInBuffer >= 5) {
                bitsInBuffer -= 5;
                int index = (bitBuffer >> bitsInBuffer) & 0x1F;
                result.Append(Alphabet[index]);
            }
        }

        if(bitsInBuffer > 0) {
            int index = (bitBuffer << (5 - bitsInBuffer)) & 0x1F;
            result.Append(Alphabet[index]);
        }

        return result.ToString();
    }

    public static byte[] Decode(string base32) {
        ArgumentException.ThrowIfNullOrWhiteSpace(base32);

        string normalized = base32.Trim().TrimEnd('=').ToUpperInvariant();
        var bytes = new List<byte>(normalized.Length * 5 / 8);
        int bitBuffer = 0;
        int bitsInBuffer = 0;

        foreach(char c in normalized) {
            int index = Alphabet.IndexOf(c);
            if(index < 0) {
                throw new FormatException($"'{c}' is not a valid Base32 character.");
            }

            bitBuffer = (bitBuffer << 5) | index;
            bitsInBuffer += 5;
            if(bitsInBuffer >= 8) {
                bitsInBuffer -= 8;
                bytes.Add((byte)((bitBuffer >> bitsInBuffer) & 0xFF));
            }
        }

        return bytes.ToArray();
    }
}
