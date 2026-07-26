using System.Text;
using DevexpressXAFBlazorOtp.Authenticator.Totp;
using Xunit;

namespace DevexpressXAFBlazorOtp.Authenticator.Tests;

// Verifies TotpGenerator against the official RFC 6238 Appendix B test vectors
// (https://www.rfc-editor.org/rfc/rfc6238#appendix-B), which use the 20-byte ASCII
// secret "12345678901234567890", HMAC-SHA1, a 30-second step, and 8-digit codes.
public class TotpGeneratorTests {
    private static readonly byte[] Rfc6238Secret = Encoding.ASCII.GetBytes("12345678901234567890");

    [Theory]
    [InlineData(59, "94287082")]
    [InlineData(1111111109, "07081804")]
    [InlineData(1111111111, "14050471")]
    [InlineData(1234567890, "89005924")]
    [InlineData(2000000000, "69279037")]
    public void GenerateCode_MatchesRfc6238TestVectors(long unixSeconds, string expectedCode) {
        var timestamp = DateTimeOffset.FromUnixTimeSeconds(unixSeconds);

        string actualCode = TotpGenerator.GenerateCode(Rfc6238Secret, timestamp, digits: 8);

        Assert.Equal(expectedCode, actualCode);
    }

    [Fact]
    public void ValidateCode_AcceptsCurrentCode() {
        var secret = TotpSecretGenerator.Generate();
        var now = DateTimeOffset.UtcNow;
        string code = TotpGenerator.GenerateCode(secret, now);

        var result = TotpGenerator.ValidateCode(secret, code, now);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void ValidateCode_RejectsWrongCode() {
        var secret = TotpSecretGenerator.Generate();
        var now = DateTimeOffset.UtcNow;

        var result = TotpGenerator.ValidateCode(secret, "000000", now);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void ValidateCode_RejectsReplayOfAnAlreadyAcceptedStep() {
        var secret = TotpSecretGenerator.Generate();
        var now = DateTimeOffset.UtcNow;
        string code = TotpGenerator.GenerateCode(secret, now);

        var first = TotpGenerator.ValidateCode(secret, code, now);
        Assert.True(first.IsValid);

        var replay = TotpGenerator.ValidateCode(secret, code, now, lastAcceptedStep: first.MatchedStep);

        Assert.False(replay.IsValid);
    }

    [Fact]
    public void ValidateCode_ToleratesOneStepOfClockDrift() {
        var secret = TotpSecretGenerator.Generate();
        var now = DateTimeOffset.UtcNow;
        string code = TotpGenerator.GenerateCode(secret, now);

        var oneStepLater = now.AddSeconds(TotpGenerator.DefaultTimeStepSeconds);
        var result = TotpGenerator.ValidateCode(secret, code, oneStepLater, driftSteps: 1);

        Assert.True(result.IsValid);
    }
}
