using System.Security.Cryptography;

namespace Orene.Xaf.Otp.EmailSms;

/// <summary>
/// Produces the code that gets sent. Replaceable mainly so that demos and integration tests
/// can pin a known value instead of reaching into the database to find out what was issued.
/// </summary>
public interface IOtpCodeGenerator {
    string GenerateCode();
}

/// <summary>
/// Default generator: <see cref="OtpEmailSmsOptions.CodeLength"/> decimal digits from
/// <see cref="RandomNumberGenerator"/>.
/// </summary>
public sealed class RandomDigitsOtpCodeGenerator : IOtpCodeGenerator {
    private readonly int length;

    public RandomDigitsOtpCodeGenerator(int length) {
        if(length is < 4 or > 12) {
            throw new ArgumentOutOfRangeException(nameof(length), length, "Code length must be between 4 and 12 digits.");
        }
        this.length = length;
    }

    public string GenerateCode() {
        Span<char> digits = stackalloc char[length];
        for(int i = 0; i < length; i++) {
            digits[i] = (char)('0' + RandomNumberGenerator.GetInt32(0, 10));
        }
        return new string(digits);
    }
}
