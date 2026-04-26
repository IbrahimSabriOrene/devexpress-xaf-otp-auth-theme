using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Actions;

namespace DevexpressXAFBlazorOtp.Blazor.Server.Controllers;

// Centralized action-control marker assignment using ActionBase.CustomizeControl.
public sealed class ActionControlStylingController : WindowController {
    private readonly HashSet<ActionBase> subscribedActions = new();

    protected override void OnActivated() {
        base.OnActivated();
        SubscribeToActionControls();
    }

    protected override void OnDeactivated() {
        foreach(var action in subscribedActions) {
            action.CustomizeControl -= Action_CustomizeControl;
        }
        subscribedActions.Clear();
        base.OnDeactivated();
    }

    private void SubscribeToActionControls() {
        if(Frame is null) {
            return;
        }

        foreach(var controller in Frame.Controllers) {
            if(controller is not Controller frameController) {
                continue;
            }

            foreach(var action in frameController.Actions) {
                if(subscribedActions.Add(action)) {
                    action.CustomizeControl += Action_CustomizeControl;
                }
            }
        }
    }

    private void Action_CustomizeControl(object sender, CustomizeControlEventArgs e) {
        if(sender is not ActionBase action || e.Control is null) {
            return;
        }

        var categoryClass = string.IsNullOrWhiteSpace(action.Category)
            ? "glass-action-unspecified"
            : $"glass-action-{action.Category.ToLowerInvariant().Replace(" ", "-")}";

        GlassCssClassHelper.AppendCssClass(e.Control, "CssClass", $"glass-action-control {categoryClass}");

        var model = GlassCssClassHelper.GetPropertyValue(
            e.Control,
            "ToolbarItemModel",
            "RibbonItemModel",
            "MenuItemModel",
            "ButtonModel",
            "Model",
            "ComponentModel");
        if(model is not null) {
            GlassCssClassHelper.AppendCssClass(model, "CssClass", $"glass-action-control {categoryClass}");
        }
    }
}
