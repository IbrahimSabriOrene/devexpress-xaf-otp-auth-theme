using DevExpress.ExpressApp;
using DevexpressXAFBlazorOtp.Authenticator.BusinessObjects;
using DevexpressXAFBlazorOtp.Authenticator.Totp;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Orene.Xaf.Otp;

namespace DevexpressXAFBlazorOtp.Authenticator;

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

        // Not a valid TOTP code — it may still be one of the one-time recovery codes.
        using(var recoveryObjectSpace = factory.CreateNonSecuredObjectSpace(typeof(UserTotpRecoveryCode))) {
            var match = recoveryObjectSpace.GetObjectsQuery<UserTotpRecoveryCode>()
                .Where(c => c.UserId == context.UserId && !c.IsUsed)
                .AsEnumerable()
                .FirstOrDefault(c => RecoveryCodeHasher.Verify(code, c.CodeHash));

            if(match != null) {
                match.IsUsed = true;
                match.UsedOnUtc = DateTime.UtcNow;
                recoveryObjectSpace.CommitChanges();
                return OtpVerificationResult.Success();
            }
        }

        return OtpVerificationResult.Fail("The verification code is invalid or has expired.");
    }
}
