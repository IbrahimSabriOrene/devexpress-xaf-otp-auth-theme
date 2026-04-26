using System.ComponentModel;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.DC;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Editors;
using DevExpress.ExpressApp.Actions;
using DevExpress.ExpressApp.Updating;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.Model.DomainLogics;
using DevExpress.ExpressApp.Model.NodeGenerators;
using DevExpress.ExpressApp.Templates;
using DevExpress.Persistent.BaseImpl.EF;

namespace DevexpressXAFBlazorOtp.Blazor.Server;

[ToolboxItemFilter("Xaf.Platform.Blazor")]
// For more typical usage scenarios, be sure to check out https://docs.devexpress.com/eXpressAppFramework/DevExpress.ExpressApp.ModuleBase.
public sealed class DevexpressXAFBlazorOtpBlazorModule : ModuleBase {
    //private void Application_CreateCustomModelDifferenceStore(object sender, CreateCustomModelDifferenceStoreEventArgs e) {
    //    e.Store = new ModelDifferenceDbStore((XafApplication)sender, typeof(ModelDifference), true, "Blazor");
    //    e.Handled = true;
    //}
    private void Application_CreateCustomUserModelDifferenceStore(object sender, CreateCustomModelDifferenceStoreEventArgs e) {
        e.Store = new ModelDifferenceDbStore((XafApplication)sender, typeof(ModelDifference), false, "Blazor");
        e.Handled = true;
    }
    public DevexpressXAFBlazorOtpBlazorModule() {
    }
    public override IEnumerable<ModuleUpdater> GetModuleUpdaters(IObjectSpace objectSpace, Version versionFromDB) {
        return ModuleUpdater.EmptyModuleUpdaters;
    }
    public override void Setup(XafApplication application) {
        base.Setup(application);
        // Uncomment this code to store the shared model differences (administrator settings in Model.XAFML) in the database.
        // For more information, refer to the following topic: https://docs.devexpress.com/eXpressAppFramework/113698/
        //application.CreateCustomModelDifferenceStore += Application_CreateCustomModelDifferenceStore;
        application.CreateCustomUserModelDifferenceStore += Application_CreateCustomUserModelDifferenceStore;
        application.CustomizeTemplate += Application_CustomizeTemplate;
    }

    private static void Application_CustomizeTemplate(object sender, CustomizeTemplateEventArgs e) {
        if(e.Template is null) {
            return;
        }

        if(e.Context == TemplateContext.PopupWindow) {
            // Supported XAF hook: normalize popup window geometry so glass-styled overlays look consistent.
            var popupTemplateSizeType = e.Template.GetType().GetInterface("IPopupWindowTemplateSize");
            if(popupTemplateSizeType is not null) {
                popupTemplateSizeType.GetProperty("MaxWidth")?.SetValue(e.Template, "100vw");
                popupTemplateSizeType.GetProperty("MaxHeight")?.SetValue(e.Template, "100vh");
                popupTemplateSizeType.GetProperty("Width")?.SetValue(e.Template, "min(1200px, 96vw)");
                popupTemplateSizeType.GetProperty("Height")?.SetValue(e.Template, "min(780px, 90vh)");
            }
        }

        var templateModel = e.Template.GetType().GetProperty("Model")?.GetValue(e.Template)
            ?? e.Template.GetType().GetProperty("ComponentModel")?.GetValue(e.Template);
        if(templateModel is not null) {
            var contextClass = "glass-template";
            if(e.Context == TemplateContext.PopupWindow) {
                contextClass = "glass-popup-template";
            }
            else if(e.Context == TemplateContext.NestedFrame) {
                contextClass = "glass-nested-template";
            }
            else if(e.Context == TemplateContext.View) {
                contextClass = "glass-view-template";
            }
            AppendCssClass(templateModel, "CssClass", contextClass);
        }
    }

    private static void AppendCssClass(object target, string propertyName, string className) {
        var property = target?.GetType().GetProperty(propertyName);
        if(property?.CanRead != true || property.CanWrite != true || property.PropertyType != typeof(string)) {
            return;
        }

        var current = property.GetValue(target) as string ?? string.Empty;
        if(current.Contains(className, StringComparison.Ordinal)) {
            return;
        }
        property.SetValue(target, string.IsNullOrWhiteSpace(current) ? className : $"{current} {className}");
    }
}
