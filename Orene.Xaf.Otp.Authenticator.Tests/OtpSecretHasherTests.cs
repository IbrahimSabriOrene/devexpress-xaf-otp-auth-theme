using Orene.Xaf.Otp;
using Xunit;

namespace Orene.Xaf.Otp.Authenticator.Tests;

// OtpSecretHasher replaced two near-identical copies (the delivered-code hasher in
// Orene.Xaf.Otp.EmailSms and the recovery-code hasher here). These pin the behaviour both
// copies relied on, so the merge cannot have quietly changed either one.
public class OtpSecretHasherTests {
    [Fact]
    public void Hash_ThenVerify_AcceptsTheSameValue() {
        var hash = OtpSecretHasher.Hash("ABCDE-FGHJK");

        Assert.True(OtpSecretHasher.Verify("ABCDE-FGHJK", hash));
    }

    [Fact]
    public void Hash_IsSaltedSoTheSameInputNeverProducesTheSameHash() {
        Assert.NotEqual(OtpSecretHasher.Hash("123456"), OtpSecretHasher.Hash("123456"));
    }

    [Fact]
    public void Verify_RejectsAWrongValue() {
        var hash = OtpSecretHasher.Hash("123456");

        Assert.False(OtpSecretHasher.Verify("123457", hash));
    }

    // Recovery codes get read off paper and retyped, so case and stray whitespace are forgiven.
    [Theory]
    [InlineData("abcde-fghjk")]
    [InlineData("  ABCDE-FGHJK  ")]
    [InlineData("AbCdE-FgHjK")]
    public void Verify_IgnoresCaseAndSurroundingWhitespace(string typedByUser) {
        var hash = OtpSecretHasher.Hash("ABCDE-FGHJK");

        Assert.True(OtpSecretHasher.Verify(typedByUser, hash));
    }

    // Digits are unaffected by that normalization, which is what lets one scheme serve the
    // delivered-code factor too — hashes written by the old EmailSms helper stay verifiable.
    [Fact]
    public void Verify_TreatsDigitCodesUnchangedByNormalization() {
        var hash = OtpSecretHasher.Hash("13579");

        Assert.True(OtpSecretHasher.Verify("13579", hash));
        Assert.False(OtpSecretHasher.Verify("13580", hash));
    }

    // Every one of these is reached by a user submitting something wrong, or by a stored value
    // that predates a format change - none of them is a programming error, so none may throw.
    [Theory]
    [InlineData(null, "100000.c2FsdA==.a2V5")]
    [InlineData("", "100000.c2FsdA==.a2V5")]
    [InlineData("123456", null)]
    [InlineData("123456", "")]
    [InlineData("123456", "not-a-hash")]
    [InlineData("123456", "notanumber.c2FsdA==.a2V5")]
    [InlineData("123456", "100000.!!!not-base64!!!.a2V5")]
    public void Verify_ReturnsFalseInsteadOfThrowingOnMalformedInput(string value, string hashedValue) {
        Assert.False(OtpSecretHasher.Verify(value, hashedValue));
    }

    // The work factor travels with the hash, so raising OtpSecretHasher.Iterations later must
    // leave everything already stored verifiable.
    [Fact]
    public void Verify_HonoursTheIterationCountStoredInTheHash() {
        var hash = OtpSecretHasher.Hash("123456");

        Assert.StartsWith($"{OtpSecretHasher.Iterations}.", hash);
        Assert.True(OtpSecretHasher.Verify("123456", hash));
    }
}
