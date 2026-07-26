using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Updating;
using DevexpressXAFBlazorOtp.Authenticator.BusinessObjects;
using DevexpressXAFBlazorOtp.Authenticator.NonPersistentObjects;

namespace DevexpressXAFBlazorOtp.Authenticator;

// Standalone XAF module that adds authenticator-app (TOTP) second-factor support.
// Referenced as a RequiredModuleType by DevexpressXAFBlazorOtp.Module so its business
// objects are exported and its schema updater runs alongside the host module.
public sealed class AuthenticatorModule : ModuleBase {
    public AuthenticatorModule() {
        AdditionalExportedTypes.Add(typeof(UserTotpCredential));
        AdditionalExportedTypes.Add(typeof(UserTotpRecoveryCode));
        // Non-persistent wizard objects (not part of the EF Core model, served by
        // NonPersistentObjectSpaceProvider, which the host app already registers).
        AdditionalExportedTypes.Add(typeof(AuthenticatorEnrollment));
        AdditionalExportedTypes.Add(typeof(AuthenticatorRecoveryCodesDisplay));
        RequiredModuleTypes.Add(typeof(DevExpress.ExpressApp.Security.SecurityModule));
    }

    public override IEnumerable<ModuleUpdater> GetModuleUpdaters(IObjectSpace objectSpace, Version versionFromDB) {
        var updater = new DatabaseUpdate.Updater(objectSpace, versionFromDB);
        return new ModuleUpdater[] { updater };
    }
}
