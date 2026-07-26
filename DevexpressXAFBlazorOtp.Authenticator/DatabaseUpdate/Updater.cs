using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Updating;

namespace DevexpressXAFBlazorOtp.Authenticator.DatabaseUpdate;

// No seed data is required for this module: schema only (UserTotpCredential /
// UserTotpRecoveryCode tables get created by the EF Core migration/model like any other
// exported type).
public class Updater : ModuleUpdater {
    public Updater(IObjectSpace objectSpace, Version currentDBVersion) :
        base(objectSpace, currentDBVersion) {
    }
}
