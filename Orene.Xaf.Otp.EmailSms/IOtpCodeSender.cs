namespace Orene.Xaf.Otp.EmailSms;

/// <summary>
/// Delivers a freshly issued code to the user. This is the seam that replaces the hard-coded
/// demo code — without an implementation registered, the factor refuses to issue a challenge
/// rather than silently letting anyone in.
/// </summary>
public interface IOtpCodeSender {
    /// <summary>
    /// Send <see cref="OtpCodeDeliveryContext.Code"/> to the user over whichever channel
    /// <see cref="OtpCodeDeliveryContext.FactorName"/> names.
    /// <para>
    /// Synchronous on purpose: XAF's <c>OnUserValidated</c> callback is synchronous, and
    /// blocking on a Task inside it is how you get a deadlock under load. Do the actual send
    /// on a queue if it is slow — this method only has to hand the message off.
    /// </para>
    /// <para>
    /// Throwing is a legitimate way to report failure; the caller logs it and shows the user a
    /// generic message.
    /// </para>
    /// </summary>
    void Send(OtpCodeDeliveryContext context);
}

/// <summary>
/// The one and only place the plaintext code exists. It is not persisted anywhere.
/// </summary>
public sealed class OtpCodeDeliveryContext {
    public OtpCodeDeliveryContext(
        IServiceProvider serviceProvider, IOtpUser user, string userName,
        string factorName, string code, DateTime expiresOnUtc) {
        ServiceProvider = serviceProvider;
        User = user;
        UserName = userName;
        FactorName = factorName;
        Code = code;
        ExpiresOnUtc = expiresOnUtc;
    }

    public IServiceProvider ServiceProvider { get; }

    /// <summary>
    /// The recipient. Cast to your own user type to reach the email address or phone number —
    /// this package has no opinion about where you keep those.
    /// </summary>
    public IOtpUser User { get; }

    public string UserName { get; }

    /// <summary>
    /// Which channel was asked for, so a single sender can serve both Email and Sms.
    /// </summary>
    public string FactorName { get; }

    /// <summary>The plaintext code. Only the hash is stored.</summary>
    public string Code { get; }

    public DateTime ExpiresOnUtc { get; }
}
