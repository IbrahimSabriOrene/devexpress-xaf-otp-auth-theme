using DevExpress.ExpressApp;

namespace Orene.Xaf.Otp;

/// <summary>
/// Registers <see cref="OtpLogonController"/> with the logon window. Add it to the
/// application's module list (or as a <c>RequiredModuleTypes</c> entry of a module that is
/// already there).
/// </summary>
public sealed class OtpModule : ModuleBase {
    public OtpModule() {
        RequiredModuleTypes.Add(typeof(DevExpress.ExpressApp.Security.SecurityModule));
        RequiredModuleTypes.Add(typeof(DevExpress.ExpressApp.ConditionalAppearance.ConditionalAppearanceModule));
    }

    public override void Setup(XafApplication application) {
        base.Setup(application);
        application.CreateCustomLogonWindowControllers += Application_CreateCustomLogonWindowControllers;
    }

    private static void Application_CreateCustomLogonWindowControllers(object? sender, CreateCustomLogonWindowControllersEventArgs e) {
        if(sender is XafApplication application) {
            e.Controllers.Add(application.CreateController<OtpLogonController>());
        }
    }
}
