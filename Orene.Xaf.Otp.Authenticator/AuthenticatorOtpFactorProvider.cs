using DevExpress.ExpressApp;
using Orene.Xaf.Otp.Authenticator.BusinessObjects;
using Orene.Xaf.Otp.Authenticator.Totp;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Orene.Xaf.Otp;

namespace Orene.Xaf.Otp.Authenticator;

/// <summary>
/// Authenticator-app (TOTP) second factor. Unlike a delivered code there is nothing to send:
/// the challenge step only confirms that the user has actually completed enrollment.
/// </summary>
public sealed class AuthenticatorOtpFactorProvider : IOtpFactorProvider {
    public string FactorName => OtpFactorNames.Authenticator;

    public OtpChallengeResult BeginChallenge(OtpFactorContext context) {
        var factory = context.ServiceProvider.GetRequiredService<INonSecuredObjectSpaceFactory>();
        using var objectSpace = factory.CreateNonSecuredObjectSpace(typeof(UserTotpCredential));

        bool isEnrolled = objectSpace.GetObjectsQuery<UserTotpCredential>()
            .Any(c => c.UserId == context.UserId && c.IsConfirmed);

        return isEnrolled
            ? OtpChallengeResult.Issued()
            : OtpChallengeResult.Fail("Authenticator app is not set up for this account.");
    }

    public OtpVerificationResult VerifyCode(OtpFactorContext context, string? code) {
        if(string.IsNullOrWhiteSpace(code)) {
            return OtpVerificationResult.Fail("Enter the verification code.");
        }

        var factory = context.ServiceProvider.GetRequiredService<INonSecuredObjectSpaceFactory>();

        using(var objectSpace = factory.CreateNonSecuredObjectSpace(typeof(UserTotpCredential))) {
            var credential = objectSpace.GetObjectsQuery<UserTotpCredential>()
                .FirstOrDefault(c => c.UserId == context.UserId && c.IsConfirmed);
            if(credential == null) {
                return OtpVerificationResult.Fail("Authenticator app is not set up for this account.");
            }

            var protector = context.ServiceProvider.GetRequiredService<IDataProtectionProvider>()
                .CreateProtector(TotpDataProtection.Purpose);
            var secret = Base32.Decode(protector.Unprotect(credential.EncryptedSecret));

            // Refuse a code that was already spent, even while its time window is still open.
            long? lastAcceptedStep = credential.LastUsedStepUtc.HasValue
                ? new DateTimeOffset(DateTime.SpecifyKind(credential.LastUsedStepUtc.Value, DateTimeKind.Utc))
                    .ToUnixTimeSeconds() / TotpGenerator.DefaultTimeStepSeconds
                : null;

            var validation = TotpGenerator.ValidateCode(secret, code, DateTimeOffset.UtcNow, lastAcceptedStep: lastAcceptedStep);
            if(validation.IsValid) {
                credential.LastUsedStepUtc = DateTimeOffset
                    .FromUnixTimeSeconds(validation.MatchedStep!.Value * TotpGenerator.DefaultTimeStepSeconds)
                    .UtcDateTime;
                objectSpace.CommitChanges();
                return OtpVerificationResult.Success();
            }
        }

        // Not a valid TOTP code — it may still be one of the one-time recovery codes, unless
        // it is shaped like a TOTP code, in which case it cannot be one and the (expensive)
        // lookup below is skipped. Recovery codes are two five-character groups drawn from an
        // alphabet with no 0 or 1, so a bare six-digit string is never one of them. Without
        // this, every mistyped TOTP code costs one PBKDF2 verification per unused recovery
        // code — ten times 100,000 iterations — turning wrong guesses into free CPU load.
        if(LooksLikeTotpCode(code)) {
            return OtpVerificationResult.Fail("The verification code is invalid or has expired.");
        }

        using(var recoveryObjectSpace = factory.CreateNonSecuredObjectSpace(typeof(UserTotpRecoveryCode))) {
            var match = recoveryObjectSpace.GetObjectsQuery<UserTotpRecoveryCode>()
                .Where(c => c.UserId == context.UserId && !c.IsUsed)
                .AsEnumerable()
                .FirstOrDefault(c => OtpSecretHasher.Verify(code, c.CodeHash));

            if(match != null) {
                match.IsUsed = true;
                match.UsedOnUtc = DateTime.UtcNow;
                recoveryObjectSpace.CommitChanges();
                return OtpVerificationResult.Success();
            }
        }

        return OtpVerificationResult.Fail("The verification code is invalid or has expired.");
    }

    // Normalised the same way TotpGenerator.ValidateCode normalises, so that a code it would
    // have accepted is never classified as a possible recovery code.
    private static bool LooksLikeTotpCode(string code) {
        var normalized = code.Trim().Replace(" ", string.Empty).Replace("-", string.Empty);
        return normalized.Length == TotpGenerator.DefaultDigits && normalized.All(char.IsAsciiDigit);
    }
}
