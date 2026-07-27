using Orene.Xaf.Otp.Authenticator.Totp;
using Xunit;

namespace Orene.Xaf.Otp.Authenticator.Tests;

public class RecoveryCodeGeneratorTests {
    [Fact]
    public void GenerateBatch_ReturnsRequestedNumberOfDistinctCodes() {
        var codes = RecoveryCodeGenerator.GenerateBatch();

        Assert.Equal(RecoveryCodeGenerator.DefaultCodeCount, codes.Count);
        Assert.Equal(codes.Count, codes.Distinct().Count());
    }

    // AuthenticatorOtpFactorProvider only falls through to the recovery-code lookup when the
    // submitted value could not be a TOTP code, because that lookup costs one PBKDF2
    // verification per stored code. The filter is only sound while no recovery code can be
    // mistaken for a TOTP code, so pin that here: if the code format ever changes to
    // something six digits long, this fails rather than silently disabling recovery codes.
    [Fact]
    public void GenerateBatch_NeverProducesCodesShapedLikeTotpCodes() {
        var codes = RecoveryCodeGenerator.GenerateBatch(count: 200);

        foreach(var code in codes) {
            var normalized = code.Replace("-", string.Empty);
            Assert.False(
                normalized.Length == TotpGenerator.DefaultDigits && normalized.All(char.IsAsciiDigit),
                $"Recovery code '{code}' is indistinguishable from a TOTP code.");
        }
    }

    // 0/O and 1/I are the pairs that actually get mistyped off a printed sheet. L is not
    // excluded — see the alphabet in RecoveryCodeGenerator.
    [Fact]
    public void GenerateBatch_ExcludesVisuallyAmbiguousCharacters() {
        var codes = RecoveryCodeGenerator.GenerateBatch(count: 200);

        foreach(var character in codes.SelectMany(code => code.Replace("-", string.Empty))) {
            Assert.DoesNotContain(character, "01OI");
        }
    }
}
