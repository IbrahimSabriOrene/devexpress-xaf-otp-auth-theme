using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Editors;

namespace DevexpressXAFBlazorOtp.Blazor.Server.Controllers;

// Applies detail-editor marker classes for consistent glass styling across editor families.
public sealed class BlazorDetailEditorStylingController : ViewController<DetailView> {
    protected override void OnViewControlsCreated() {
        base.OnViewControlsCreated();
        ApplyDetailEditorMarkers();
    }

    private void ApplyDetailEditorMarkers() {
        if(View is null) {
            return;
        }

        foreach(var item in View.GetItems<ViewItem>()) {
            if(item?.Control is null) {
                continue;
            }

            var model = GlassCssClassHelper.GetPropertyValue(item.Control, "Model", "ComponentModel");
            if(model is not null) {
                GlassCssClassHelper.AppendCssClass(model, "CssClass", "glass-detail-editor");
                ApplyDropDownClass(model);
            }
        }
    }

    private static void ApplyDropDownClass(object componentModel) {
        // Popup-based editors render at the document root, so force a stable dropdown class.
        GlassCssClassHelper.AppendCssClass(componentModel, "DropDownCssClass", "glass-dropdown");
        GlassCssClassHelper.AppendCssClass(componentModel, "DropDownBodyCssClass", "glass-dropdown-body");
    }
}
