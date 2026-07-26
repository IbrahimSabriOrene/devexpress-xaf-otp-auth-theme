using System.Text;
using DevexpressXAFBlazorOtp.Authenticator.Totp;
using Xunit;

namespace DevexpressXAFBlazorOtp.Authenticator.Tests;

public class Base32Tests {
    // RFC 4648 test vectors (section 10).
    [Theory]
    [InlineData("", "")]
    [InlineData("f", "MY======")]
    [InlineData("fo", "MZXQ====")]
    [InlineData("foo", "MZXW6===")]
    [InlineData("foob", "MZXW6YQ=")]
    [InlineData("fooba", "MZXW6YTB")]
    [InlineData("foobar", "MZXW6YTBOI======")]
    public void Encode_MatchesRfc4648TestVectors(string input, string expectedPadded) {
        string expected = expectedPadded.TrimEnd('=');

        string actual = Base32.Encode(Encoding.ASCII.GetBytes(input));

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("MY======")]
    [InlineData("MZXW6YTBOI======")]
    public void Decode_RoundTripsWithPaddedOrUnpaddedInput(string padded) {
        byte[] fromPadded = Base32.Decode(padded);
        byte[] fromUnpadded = Base32.Decode(padded.TrimEnd('='));

        Assert.Equal(fromPadded, fromUnpadded);
    }

    [Fact]
    public void EncodeThenDecode_RoundTripsRandomSecret() {
        var secret = TotpSecretGenerator.Generate();

        var roundTripped = Base32.Decode(Base32.Encode(secret));

        Assert.Equal(secret, roundTripped);
    }
}
