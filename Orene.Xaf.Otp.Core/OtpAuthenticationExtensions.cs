using DevExpress.ExpressApp.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Orene.Xaf.Otp;

/// <summary>
/// Turns XAF's password authentication into two-step authentication.
/// </summary>
public static class OtpAuthenticationExtensions {
    /// <summary>
    /// Sets <see cref="OtpLogonParameters"/> as the logon parameters type and installs the
    /// <c>OnUserValidated</c> handler that drives the challenge/verify cycle.
    /// <para>
    /// Extends <see cref="AuthenticationStandardProviderOptions"/> rather than the security
    /// builder because that options type lives in the UI-neutral
    /// <c>DevExpress.ExpressApp.Security</c> assembly. A <c>AddOtpAuthentication(this
    /// IBlazorSecurityBuilder)</c> would read marginally better at the call site but would put
    /// a hard Blazor reference in this package, which WinForms and Web API hosts would then
    /// carry for nothing.
    /// </para>
    /// </summary>
    /// <example>
    /// <code>
    /// builder.Security
    ///     .UseIntegratedMode(options => { /* ... */ })
    ///     .AddPasswordAuthentication(options => {
    ///         options.IsSupportChangePassword = true;
    ///         options.UseOtp();
    ///     });
    /// </code>
    /// </example>
    public static AuthenticationStandardProviderOptions UseOtp(
        this AuthenticationStandardProviderOptions options,
        Action<OtpAuthenticationOptions>? configure = null) {
        ArgumentNullException.ThrowIfNull(options);

        var otpOptions = new OtpAuthenticationOptions();
        configure?.Invoke(otpOptions);

        options.LogonParametersType = typeof(OtpLogonParameters);
        options.Events.OnUserValidated += context => Handle(context, otpOptions);
        return options;
    }

    private static void Handle(ValidateUserContext context, OtpAuthenticationOptions options) {
        if(context.LogonParameters is not OtpLogonParameters logonParameters) {
            return;
        }
        if(context.User is not IOtpUser otpUser) {
            return;
        }
        if(options.SkipChallenge?.Invoke(context.ServiceProvider, otpUser) == true) {
            return;
        }

        var factorName = otpUser.OtpFactorName;
        if(string.IsNullOrWhiteSpace(factorName)) {
            // No second factor configured for this user: password alone is enough.
            return;
        }

        var userName = (context.User as ISecurityUser)?.UserName ?? string.Empty;

        var provider = context.ServiceProvider
            .GetServices<IOtpFactorProvider>()
            .FirstOrDefault(p => string.Equals(p.FactorName, factorName, StringComparison.OrdinalIgnoreCase));

        if(provider == null) {
            Log(context, userName, factorName,
                $"No {nameof(IOtpFactorProvider)} is registered for factor '{factorName}'.");
            FailWithoutPenalty(context, userName, options.UnknownFactorMessage);
            return;
        }

        var factorContext = new OtpFactorContext(context.ServiceProvider, otpUser, userName);

        try {
            if(logonParameters.IsOtpStep) {
                var verification = provider.VerifyCode(factorContext, logonParameters.OtpCode);
                if(verification.IsVerified) {
                    Reset(logonParameters);
                    return;
                }
                // The one genuinely wrong credential in this method, and so the only failure
                // allowed to count towards lockout. Left as a plain assignment on purpose.
                context.ValidationError = new AuthenticationException(
                    userName, verification.ErrorMessage ?? options.InvalidCodeMessage);
                return;
            }

            var challenge = provider.BeginChallenge(factorContext);
            if(!challenge.IsChallengeIssued) {
                // The factor could not be offered — an SMS gateway that is down, or a user
                // marked as using a factor they never enrolled in. The user has supplied
                // nothing wrong, so locking them out would turn an outage into an outage plus
                // a lockout.
                FailWithoutPenalty(context, userName, challenge.ErrorMessage ?? options.UnknownFactorMessage);
                return;
            }

            logonParameters.IsOtpStep = true;
            logonParameters.CachedPassword = logonParameters.Password;
            logonParameters.OtpCode = null;
            // Block this submit so the form comes back asking for the code. The empty message
            // is what keeps the logon view from showing a red "logon failed" banner on what is
            // really just step one of two; the application's OnLogonFailed override recognises
            // IsOtpStep and treats it as handled.
            FailWithoutPenalty(context, userName, string.Empty);
        }
        catch(Exception exception) {
            Log(context, userName, factorName, "The OTP factor threw.", exception);
            FailWithoutPenalty(context, userName, options.UnexpectedErrorMessage);
        }
    }

    /// <summary>
    /// Blocks the sign-in without letting it count towards user lockout.
    /// <para>
    /// Every path through <see cref="Handle"/> except a genuinely wrong code fails for a
    /// reason the user is not responsible for: step one of two completing normally, a factor
    /// that could not be offered, a missing registration, a provider that threw. XAF charges
    /// a failed-access attempt for any validation error regardless, so each of those has to
    /// clear the counter explicitly or infrastructure problems would lock users out.
    /// </para>
    /// </summary>
    private static void FailWithoutPenalty(ValidateUserContext context, string userName, string message) {
        ClearAccessFailedCount(context.User);
        context.ValidationError = new AuthenticationException(userName, message);
    }

    /// <summary>
    /// Zeroes the user's failed-access counter, cancelling out the lockout strike XAF is
    /// about to charge for the validation error the caller is setting.
    /// <para>
    /// Not cosmetic. <c>AuthenticationStandard.Authenticate</c> treats any
    /// <c>ValidationError</c> coming out of <c>OnUserValidated</c> as a failed sign-in and
    /// calls <c>IUserLockout.AccessFailed</c>, which increments a counter that has no time
    /// decay and only resets on a fully completed sign-in. Issuing a challenge sets a
    /// <c>ValidationError</c> on purpose — it is step one of two, not a failure — so without
    /// this, five *abandoned* sign-ins (code never arrived, browser closed) lock the account
    /// out having never involved a wrong password or a wrong code.
    /// </para>
    /// <para>
    /// Zeroing rather than decrementing is deliberate: XAF skips the increment entirely when
    /// the counter is negative, so leaving -1 to "cancel" the increment would permanently
    /// exempt the user from lockout. Zeroing makes every challenge leave the counter at
    /// exactly 1, so abandoned attempts cannot accumulate, while wrong codes still climb
    /// 2, 3, 4, 5 and lock out normally. Clearing earlier wrong-password strikes once the
    /// correct password has been supplied is the same policy XAF itself applies on success.
    /// </para>
    /// </summary>
    private static void ClearAccessFailedCount(object user) {
        // A negative count is XAF's "lockout does not apply to this user" sentinel — leave it.
        if(user is ISecurityUserLockout { AccessFailedCount: > 0 } lockoutUser) {
            // The same instance, in the same Object Space, that XAF is about to increment and
            // commit — so this rides along on that commit rather than needing one of its own.
            lockoutUser.AccessFailedCount = 0;
        }
    }

    private static void Reset(OtpLogonParameters logonParameters) {
        logonParameters.IsOtpStep = false;
        logonParameters.OtpCode = null;
        logonParameters.CachedPassword = null;
    }

    private static void Log(
        ValidateUserContext context, string userName, string factorName,
        string message, Exception? exception = null) {
        context.ServiceProvider.GetService<ILoggerFactory>()
            ?.CreateLogger(typeof(OtpAuthenticationExtensions).FullName!)
            .LogError(exception, "{Message} User '{UserName}', factor '{Factor}'.", message, userName, factorName);
    }
}
