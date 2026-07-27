using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Orene.Xaf.Otp.EmailSms;

public static class OtpEmailSmsServiceCollectionExtensions {
    /// <summary>
    /// Registers a delivered-code factor under <paramref name="factorName"/>. Call it once per
    /// channel you support — typically <c>OtpFactorNames.Email</c> and
    /// <c>OtpFactorNames.Sms</c>; both then reach the same <see cref="IOtpCodeSender"/>, which
    /// switches on <see cref="OtpCodeDeliveryContext.FactorName"/>.
    /// <para>
    /// You must also register an <see cref="IOtpCodeSender"/>; without one the factor throws
    /// rather than issuing a challenge it cannot deliver.
    /// </para>
    /// </summary>
    public static IServiceCollection AddOtpDeliveredCodeFactor(
        this IServiceCollection services,
        string factorName,
        Action<OtpEmailSmsOptions>? configure = null) {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(factorName);

        services.AddOptions<OtpEmailSmsOptions>(factorName);
        if(configure != null) {
            // Named after the factor, not the default unnamed instance. With unnamed options
            // every channel's configure delegate would land on one shared object — configuring
            // a 10-minute lifetime for Email would silently give Sms one too, last call
            // winning — which defeats the point of registering each channel separately.
            services.Configure(factorName, configure);
        }

        services.AddSingleton<IOtpFactorProvider>(sp =>
            new EmailSmsOtpFactorProvider(factorName, sp.GetRequiredService<IOptionsMonitor<OtpEmailSmsOptions>>()));
        return services;
    }
}
