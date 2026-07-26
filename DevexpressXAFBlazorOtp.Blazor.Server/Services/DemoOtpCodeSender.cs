using Microsoft.Extensions.Logging;
using Orene.Xaf.Otp.EmailSms;

namespace DevexpressXAFBlazorOtp.Blazor.Server.Services;

/// <summary>
/// Stand-in for a real email/SMS gateway: writes the code to the log instead of sending it.
/// <para>
/// This is the seam a real deployment replaces — swap this registration for one that calls
/// your SMTP server or SMS provider and nothing else about the OTP flow changes.
/// </para>
/// </summary>
public sealed class DemoOtpCodeSender : IOtpCodeSender {
    private readonly ILogger<DemoOtpCodeSender> logger;

    public DemoOtpCodeSender(ILogger<DemoOtpCodeSender> logger) {
        this.logger = logger;
    }

    public void Send(OtpCodeDeliveryContext context) {
        logger.LogWarning(
            "DEMO ONLY - no message was actually sent. {Factor} code for '{UserName}' is {Code} (expires {ExpiresOnUtc:u}).",
            context.FactorName, context.UserName, context.Code, context.ExpiresOnUtc);
    }
}

/// <summary>
/// Issues the fixed code this sample has always used, so the demo stays reproducible without
/// anyone having to read it out of the log. A real deployment simply does not register this,
/// and the package falls back to <see cref="RandomDigitsOtpCodeGenerator"/>.
/// </summary>
public sealed class DemoOtpCodeGenerator : IOtpCodeGenerator {
    public const string DemoCode = "13579";

    public string GenerateCode() => DemoCode;
}
