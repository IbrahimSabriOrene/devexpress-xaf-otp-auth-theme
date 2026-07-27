using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Updating;
using Orene.Xaf.Otp.Authenticator.BusinessObjects;
using Orene.Xaf.Otp.Authenticator.NonPersistentObjects;

namespace Orene.Xaf.Otp.Authenticator;

// Standalone XAF module that adds authenticator-app (TOTP) second-factor support.
// Add it to the application's module list, or name it as a RequiredModuleType of a module
// that is already there, so its business objects are exported and its schema updater runs.
public sealed class AuthenticatorModule : ModuleBase {
    public AuthenticatorModule() {
        AdditionalExportedTypes.Add(typeof(UserTotpCredential));
        AdditionalExportedTypes.Add(typeof(UserTotpRecoveryCode));
        // Non-persistent wizard objects (not part of the EF Core model, served by
        // NonPersistentObjectSpaceProvider, which the host app already registers).
        AdditionalExportedTypes.Add(typeof(AuthenticatorEnrollment));
        AdditionalExportedTypes.Add(typeof(AuthenticatorRecoveryCodesDisplay));
        // OtpModule is what puts OtpLogonController on the logon window, and without that
        // controller the second step never renders — the factor below would be resolved and
        // then have nowhere to collect a code. Declaring it here rather than leaving it to the
        // application is what makes this module usable on its own: an adopter who wants TOTP
        // and nothing else would otherwise get a silent half-configured sign-in.
        // (OtpModule brings SecurityModule with it, so that is not repeated here.)
        RequiredModuleTypes.Add(typeof(OtpModule));
    }

    public override IEnumerable<ModuleUpdater> GetModuleUpdaters(IObjectSpace objectSpace, Version versionFromDB) {
        var updater = new DatabaseUpdate.Updater(objectSpace, versionFromDB);
        return new ModuleUpdater[] { updater };
    }
}
