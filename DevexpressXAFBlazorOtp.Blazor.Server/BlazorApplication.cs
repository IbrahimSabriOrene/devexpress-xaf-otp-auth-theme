using DevExpress.ExpressApp;
using DevExpress.ExpressApp.ApplicationBuilder;
using DevExpress.ExpressApp.Blazor;
using DevExpress.ExpressApp.Security;
using DevExpress.ExpressApp.Security.ClientServer;
using DevExpress.ExpressApp.Blazor.SystemModule;
using DevExpress.ExpressApp.SystemModule;
using DevExpress.ExpressApp.Templates;
using DevexpressXAFBlazorOtp.Blazor.Server.Templates;
using DevexpressXAFBlazorOtp.Module.Authentication;
using DevexpressXAFBlazorOtp.Module.BusinessObjects;
using Microsoft.EntityFrameworkCore;
using DevExpress.ExpressApp.EFCore;
using DevExpress.EntityFrameworkCore.Security;
using DevExpress.ExpressApp.MultiTenancy;
using Microsoft.Extensions.DependencyInjection;

namespace DevexpressXAFBlazorOtp.Blazor.Server;

public class DevexpressXAFBlazorOtpBlazorApplication : BlazorApplication {
    public DevexpressXAFBlazorOtpBlazorApplication() {
        ApplicationName = "DevexpressXAFBlazorOtp";
        CheckCompatibilityType = DevExpress.ExpressApp.CheckCompatibilityType.DatabaseSchema;
        DatabaseVersionMismatch += DevexpressXAFBlazorOtpBlazorApplication_DatabaseVersionMismatch;
    }
    protected override void OnSetupStarted() {
        base.OnSetupStarted();
#if DEBUG
        if(System.Diagnostics.Debugger.IsAttached && CheckCompatibilityType == CheckCompatibilityType.DatabaseSchema) {
            DatabaseUpdateMode = DatabaseUpdateMode.UpdateDatabaseAlways;
        }
#endif
    }

    protected override IFrameTemplate CreateDefaultTemplate(TemplateContext context) {
        if(context == TemplateContext.LogonWindow) {
            return new CustomLogonTemplate();
        }
        if(context == TemplateContext.ApplicationWindow) {
            // Official XAF extension point for full shell replacement.
            return new GlassMainFormTemplate((IModelOptionsBlazor)Model.Options) {
                AboutInfoString = AboutInfo.Instance.GetAboutInfoString(this)
            };
        }
        if(context == TemplateContext.PopupWindow) {
            return new GlassPopupWindowTemplate();
        }
        if(context == TemplateContext.NestedFrame) {
            return new GlassNestedFrameTemplate();
        }
        if(context == TemplateContext.View && ((IModelOptionsBlazor)Model.Options).UIType == UIType.TabbedMDI) {
            return new GlassDetailFormTemplate(((IModelOptionsBlazor)Model.Options).ShowTabImage);
        }
        return base.CreateDefaultTemplate(context);
    }

    protected override bool OnLogonFailed(object logonParameters, Exception e) {
        // OTP challenge step intentionally blocks initial submit to switch UI into OTP mode.
        // Treat this branch as handled to avoid showing "logon failed" text.
        if(logonParameters is AuthenticationOtpLogonParameters otpLogonParameters && otpLogonParameters.IsOtpStep) {
            return true;
        }
        return base.OnLogonFailed(logonParameters, e);
    }

    private void DevexpressXAFBlazorOtpBlazorApplication_DatabaseVersionMismatch(object sender, DatabaseVersionMismatchEventArgs e) {
#if EASYTEST
        e.Updater.Update();
        e.Handled = true;
#else
        if(System.Diagnostics.Debugger.IsAttached || TenantId != null) {
            e.Updater.Update();
            e.Handled = true;
        }
        else {
            string message = "The application cannot connect to the specified database, " +
                "because the database doesn't exist, its version is older " +
                "than that of the application or its schema does not match " +
                "the ORM data model structure. To avoid this error, use one " +
                "of the solutions from the https://www.devexpress.com/kb=T367835 KB Article.";

            if(e.CompatibilityError != null && e.CompatibilityError.Exception != null) {
                message += "\r\n\r\nInner exception: " + e.CompatibilityError.Exception.Message;
            }
            throw new InvalidOperationException(message);
        }
#endif
    }
    Guid? TenantId {
        get {
            return ServiceProvider?.GetService<ITenantProvider>()?.TenantId;
        }
    }
}
