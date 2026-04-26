using DevExpress.ExpressApp;

namespace DevexpressXAFBlazorOtp.Blazor.Server.Controllers;

// Keeps template-level marker assignment isolated from view editor customization.
public sealed class TemplateCssMarkerController : ViewController<View> {
    protected override void OnActivated() {
        base.OnActivated();
        if(Frame is null) {
            return;
        }

        Frame.TemplateChanged += Frame_TemplateChanged;
        ApplyTemplateMarkers();
    }

    protected override void OnViewControlsCreated() {
        base.OnViewControlsCreated();
        ApplyTemplateMarkers();
    }

    protected override void OnDeactivated() {
        if(Frame is not null) {
            Frame.TemplateChanged -= Frame_TemplateChanged;
        }
        base.OnDeactivated();
    }

    private void Frame_TemplateChanged(object sender, EventArgs e) => ApplyTemplateMarkers();

    private void ApplyTemplateMarkers() {
        if(Frame?.Template is null) {
            return;
        }

        ApplyTemplateClass("Toolbar", "glass-toolbar-runtime");
        ApplyTemplateClass("HeaderToolbar", "glass-header-toolbar-runtime");
        ApplyTemplateClass("ListEditorActionColumnAdapter", "glass-list-inline-actions");
        ApplyTemplateClass("DxContextMenuAdapter", "glass-context-menu-actions");
    }

    private void ApplyTemplateClass(string adapterPropertyName, string cssClass) {
        var adapter = GlassCssClassHelper.GetPropertyValue(Frame?.Template, adapterPropertyName);
        if(adapter is null) {
            return;
        }

        var model = GlassCssClassHelper.GetPropertyValue(adapter, "ToolbarModel", "ComponentModel", "Model");
        if(model is not null) {
            GlassCssClassHelper.AppendCssClass(model, "CssClass", cssClass);
        }
    }
}
