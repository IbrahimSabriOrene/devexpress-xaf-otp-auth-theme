using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Actions;
using DevExpress.ExpressApp.SystemModule;
using System;

namespace DevexpressXAFBlazorOtp.Blazor.Server.Controllers;

// Ensures navigation adapters always carry a stable glass CSS marker.
public sealed class GlassNavigationController : WindowController {
    private ShowNavigationItemController navigationController;

    protected override void OnActivated() {
        base.OnActivated();
        navigationController = Frame?.GetController<ShowNavigationItemController>();
        if(navigationController?.ShowNavigationItemAction is null) {
            return;
        }

        navigationController.ShowNavigationItemAction.CustomizeControl += ShowNavigationItemAction_CustomizeControl;
    }

    protected override void OnDeactivated() {
        if(navigationController?.ShowNavigationItemAction is not null) {
            navigationController.ShowNavigationItemAction.CustomizeControl -= ShowNavigationItemAction_CustomizeControl;
        }
        navigationController = null;
        base.OnDeactivated();
    }

    private static void ShowNavigationItemAction_CustomizeControl(object sender, CustomizeControlEventArgs e) {
        if(e.Control is null) {
            return;
        }

        var typeName = e.Control.GetType().Name;
        if(!typeName.Contains("DxAccordionAdapter", StringComparison.Ordinal)
            && !typeName.Contains("DxTreeViewAdapter", StringComparison.Ordinal)
            && !typeName.Contains("ShowNavigationItemActionControl", StringComparison.Ordinal)) {
            return;
        }

        GlassCssClassHelper.AppendCssClass(e.Control, "CssClass", "glass-nav");

        var model = GlassCssClassHelper.GetPropertyValue(e.Control, "ComponentModel", "Model");
        if(model is not null) {
            GlassCssClassHelper.AppendCssClass(model, "CssClass", "glass-nav");
        }
    }
}
