using DevExpress.ExpressApp;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Orene.Xaf.Otp.EmailSms.BusinessObjects;

namespace Orene.Xaf.Otp.EmailSms;

/// <summary>
/// Second factor built on a short code delivered out of band. One instance is registered per
/// channel, so Email and Sms are two registrations of this same class differing only in
/// <see cref="FactorName"/>.
/// </summary>
public sealed class EmailSmsOtpFactorProvider : IOtpFactorProvider {
    private readonly IOptionsMonitor<OtpEmailSmsOptions> options;

    public EmailSmsOtpFactorProvider(string factorName, IOptionsMonitor<OtpEmailSmsOptions> options) {
        ArgumentException.ThrowIfNullOrWhiteSpace(factorName);
        FactorName = factorName;
        this.options = options;
    }

    public string FactorName { get; }

    /// <summary>
    /// Options registered under this factor's name, so that each channel is configured
    /// independently. Falls back to defaults when the channel was registered without a
    /// configure delegate.
    /// </summary>
    private OtpEmailSmsOptions Settings => options.Get(FactorName);

    public OtpChallengeResult BeginChallenge(OtpFactorContext context) {
        var settings = Settings;
        var factory = context.ServiceProvider.GetRequiredService<INonSecuredObjectSpaceFactory>();
        using var objectSpace = factory.CreateNonSecuredObjectSpace(typeof(TwoFactorAuth));

        var nowUtc = DateTime.UtcNow;
        var activeOtp = FindActiveCode(objectSpace, context.UserId, nowUtc);
        if(activeOtp != null && settings.ReuseActiveCode) {
            // A code is already out there and still valid — do not send a second one and, more
            // importantly, do not invalidate the first.
            return OtpChallengeResult.Issued();
        }

        var sender = context.ServiceProvider.GetService<IOtpCodeSender>();
        if(sender == null) {
            throw new InvalidOperationException(
                $"No {nameof(IOtpCodeSender)} is registered, so the '{FactorName}' code cannot be delivered. " +
                $"Register one with services.AddSingleton<{nameof(IOtpCodeSender)}, YourSender>().");
        }

        var generator = context.ServiceProvider.GetService<IOtpCodeGenerator>()
            ?? new RandomDigitsOtpCodeGenerator(settings.CodeLength);
        var code = generator.GenerateCode();
        var expiresOnUtc = nowUtc.Add(settings.Lifetime);

        // Retire anything still outstanding, so only the newest code can be redeemed.
        foreach(var staleOtp in objectSpace.GetObjectsQuery<TwoFactorAuth>()
                    .Where(x => x.UserId == context.UserId && !x.IsUsed)) {
            staleOtp.IsUsed = true;
        }

        var record = objectSpace.CreateObject<TwoFactorAuth>();
        record.UserId = context.UserId;
        record.OtpCode = OtpSecretHasher.Hash(code);
        record.IsUsed = false;
        record.CreatedOnUtc = nowUtc;
        record.ExpireDate = expiresOnUtc;
        objectSpace.CommitChanges();

        try {
            sender.Send(new OtpCodeDeliveryContext(
                context.ServiceProvider, context.User, context.UserName, FactorName, code, expiresOnUtc));
        }
        catch(Exception exception) {
            // The code is committed but undeliverable. Burn it rather than leaving a valid
            // code the user never received.
            record.IsUsed = true;
            objectSpace.CommitChanges();

            // Logged here rather than rethrown: rethrowing would surface as the caller's
            // generic "unexpected error", which tells the user nothing and buries the cause.
            // "Could not send" is both accurate and actionable, and the exception still
            // reaches the log for whoever has to work out why the gateway refused it.
            context.ServiceProvider.GetService<ILoggerFactory>()
                ?.CreateLogger(typeof(EmailSmsOtpFactorProvider).FullName!)
                .LogError(exception, "Could not deliver the '{Factor}' code to user '{UserName}'.",
                    FactorName, context.UserName);
            return OtpChallengeResult.Fail(settings.DeliveryFailedMessage);
        }

        return OtpChallengeResult.Issued();
    }

    public OtpVerificationResult VerifyCode(OtpFactorContext context, string? code) {
        if(string.IsNullOrWhiteSpace(code)) {
            return OtpVerificationResult.Fail("Enter the verification code.");
        }

        var factory = context.ServiceProvider.GetRequiredService<INonSecuredObjectSpaceFactory>();
        using var objectSpace = factory.CreateNonSecuredObjectSpace(typeof(TwoFactorAuth));

        var activeOtp = FindActiveCode(objectSpace, context.UserId, DateTime.UtcNow);
        if(activeOtp == null || !OtpSecretHasher.Verify(code, activeOtp.OtpCode)) {
            return OtpVerificationResult.Fail("The verification code is invalid or has expired.");
        }

        activeOtp.IsUsed = true;
        objectSpace.CommitChanges();
        return OtpVerificationResult.Success();
    }

    private static TwoFactorAuth? FindActiveCode(IObjectSpace objectSpace, Guid userId, DateTime nowUtc) =>
        objectSpace.GetObjectsQuery<TwoFactorAuth>()
            .Where(x => x.UserId == userId && !x.IsUsed && x.ExpireDate > nowUtc)
            .OrderByDescending(x => x.CreatedOnUtc)
            .FirstOrDefault();
}
