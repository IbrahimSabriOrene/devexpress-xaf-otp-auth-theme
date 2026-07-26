namespace DevexpressXAFBlazorOtp.Authenticator.Totp;

public static class TotpDataProtection {
    /// <summary>
    /// Data Protection purpose string used to encrypt <c>UserTotpCredential.EncryptedSecret</c>.
    /// <para>
    /// This is stored data's format, not an identifier: the purpose is mixed into key
    /// derivation, so changing this string makes every existing enrollment permanently
    /// undecryptable and silently locks out every enrolled user. It must survive class
    /// renames, namespace moves and package renames unchanged — which is why it is a literal
    /// here rather than <c>typeof(...).FullName</c>.
    /// </para>
    /// </summary>
    public const string Purpose = "DevexpressXAFBlazorOtp.Authenticator.TotpSecret";
}
