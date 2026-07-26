using DevExpress.ExpressApp;
using Orene.Xaf.Otp.EmailSms.BusinessObjects;

namespace Orene.Xaf.Otp.EmailSms;

/// <summary>
/// Exports <see cref="TwoFactorAuth"/> so XAF knows the type and creates its table. The
/// consuming application still has to expose a <c>DbSet&lt;TwoFactorAuth&gt;</c> on its own
/// DbContext — EF Core builds its model from the context, not from XAF's module list.
/// </summary>
public sealed class OtpEmailSmsModule : ModuleBase {
    public OtpEmailSmsModule() {
        AdditionalExportedTypes.Add(typeof(TwoFactorAuth));
        RequiredModuleTypes.Add(typeof(OtpModule));
    }
}
