using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace DevexpressXAFBlazorOtp.Authenticator.Totp;

public readonly record struct TotpValidationResult(bool IsValid, long? MatchedStep);

// RFC 6238 (TOTP) on top of RFC 4226 (HOTP), HMAC-SHA1, 30-second step, 6 digits.
public static class TotpGenerator {
    public const int DefaultDigits = 6;
    public const int DefaultTimeStepSeconds = 30;

    public static string GenerateCode(byte[] secret, DateTimeOffset timestamp, int digits = DefaultDigits, int timeStepSeconds = DefaultTimeStepSeconds) {
        long step = GetStep(timestamp, timeStepSeconds);
        return ComputeHotp(secret, step, digits);
    }

    // Checks the current time step plus/minus driftSteps (to tolerate clock skew between
    // the server and the user's device). lastAcceptedStep rejects replay of a step that was
    // already consumed by a previous successful login.
    public static TotpValidationResult ValidateCode(
            byte[] secret,
            string? code,
            DateTimeOffset timestamp,
            int driftSteps = 1,
            long? lastAcceptedStep = null,
            int digits = DefaultDigits,
            int timeStepSeconds = DefaultTimeStepSeconds) {
        if(string.IsNullOrWhiteSpace(code)) {
            return new TotpValidationResult(false, null);
        }

        string normalizedCode = code.Trim().Replace(" ", string.Empty).Replace("-", string.Empty);
        if(normalizedCode.Length != digits || !normalizedCode.All(char.IsAsciiDigit)) {
            return new TotpValidationResult(false, null);
        }

        long currentStep = GetStep(timestamp, timeStepSeconds);
        byte[] candidateBytes = Encoding.ASCII.GetBytes(normalizedCode);

        for(int offset = -driftSteps; offset <= driftSteps; offset++) {
            long candidateStep = currentStep + offset;
            if(candidateStep < 0) {
                continue;
            }
            if(lastAcceptedStep.HasValue && candidateStep <= lastAcceptedStep.Value) {
                continue;
            }

            string expectedCode = ComputeHotp(secret, candidateStep, digits);
            if(CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(expectedCode), candidateBytes)) {
                return new TotpValidationResult(true, candidateStep);
            }
        }

        return new TotpValidationResult(false, null);
    }

    private static long GetStep(DateTimeOffset timestamp, int timeStepSeconds) {
        return (long)(timestamp - DateTimeOffset.UnixEpoch).TotalSeconds / timeStepSeconds;
    }

    private static string ComputeHotp(byte[] secret, long counter, int digits) {
        byte[] counterBytes = new byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counterBytes, counter);

        using var hmac = new HMACSHA1(secret);
        byte[] hash = hmac.ComputeHash(counterBytes);

        int offset = hash[^1] & 0x0F;
        int binaryCode =
            ((hash[offset] & 0x7F) << 24) |
            ((hash[offset + 1] & 0xFF) << 16) |
            ((hash[offset + 2] & 0xFF) << 8) |
            (hash[offset + 3] & 0xFF);

        int truncated = binaryCode % (int)Math.Pow(10, digits);
        return truncated.ToString(new string('0', digits));
    }
}
