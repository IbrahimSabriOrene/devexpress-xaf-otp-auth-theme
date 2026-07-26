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
            context.ValidationError = new AuthenticationException(userName, options.UnknownFactorMessage);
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
                context.ValidationError = new AuthenticationException(
                    userName, verification.ErrorMessage ?? options.InvalidCodeMessage);
                return;
            }

            var challenge = provider.BeginChallenge(factorContext);
            if(!challenge.IsChallengeIssued) {
                context.ValidationError = new AuthenticationException(
                    userName, challenge.ErrorMessage ?? options.UnknownFactorMessage);
                return;
            }

            logonParameters.IsOtpStep = true;
            logonParameters.CachedPassword = logonParameters.Password;
            logonParameters.OtpCode = null;
            // Block this submit so the form comes back asking for the code. The empty message
            // is what keeps the logon view from showing a red "logon failed" banner on what is
            // really just step one of two; the application's OnLogonFailed override recognises
            // IsOtpStep and treats it as handled.
            context.ValidationError = new AuthenticationException(userName, string.Empty);
        }
        catch(Exception exception) {
            Log(context, userName, factorName, "OTP verification failed.", exception);
            context.ValidationError = new AuthenticationException(userName, options.UnexpectedErrorMessage);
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
