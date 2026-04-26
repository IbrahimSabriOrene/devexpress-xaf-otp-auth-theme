using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Editors;

namespace DevexpressXAFBlazorOtp.Blazor.Server.Controllers;

// Applies list/grid-specific marker classes and keeps this logic out of detail views.
public sealed class BlazorGridStylingController : ViewController<ListView> {
    protected override void OnViewControlsCreated() {
        base.OnViewControlsCreated();
        ApplyGridMarkers();
    }

    private void ApplyGridMarkers() {
        if(View?.Editor is null) {
            return;
        }

        if(!View.Editor.GetType().Name.Contains("DxGridListEditor", StringComparison.Ordinal)) {
            return;
        }

        GlassCssClassHelper.AppendCssClass(View.Editor, "CssClass", "glass-grid-editor");

        var gridModel = GlassCssClassHelper.GetPropertyValue(View.Editor, "GridModel");
        if(gridModel is not null) {
            GlassCssClassHelper.AppendCssClass(gridModel, "CssClass", "glass-grid-model");
        }

        var rowContextMenuModel = GlassCssClassHelper.GetPropertyValue(View.Editor, "RowContextMenuModel");
        if(rowContextMenuModel is not null) {
            GlassCssClassHelper.AppendCssClass(rowContextMenuModel, "CssClass", "glass-grid-context-menu");
        }
    }
}
