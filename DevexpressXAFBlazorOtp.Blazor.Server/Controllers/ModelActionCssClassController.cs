using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Actions;

namespace DevexpressXAFBlazorOtp.Blazor.Server.Controllers;

// Applies model-level CSS class hints so action styling stays model-driven and deterministic.
public sealed class ModelActionCssClassController : WindowController {
    protected override void OnActivated() {
        base.OnActivated();
        if(Frame is null) {
            return;
        }

        foreach(var controller in Frame.Controllers) {
            if(controller is not Controller frameController) {
                continue;
            }

            foreach(var action in frameController.Actions) {
                ApplyModelCssClass(action);
            }
        }
    }

    private static void ApplyModelCssClass(ActionBase action) {
        if(action?.Model is null) {
            return;
        }

        var categoryClass = string.IsNullOrWhiteSpace(action.Category)
            ? "glass-model-action-unspecified"
            : $"glass-model-action-{action.Category.ToLowerInvariant().Replace(" ", "-")}";

        GlassCssClassHelper.AppendCssClass(action.Model, "CustomCSSClassName", categoryClass);
    }
}
