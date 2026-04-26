using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Actions;
using DevExpress.ExpressApp.Blazor.Services;
using Microsoft.Extensions.DependencyInjection;
using System.ComponentModel;

namespace DevexpressXAFBlazorOtp.Blazor.Server.Controllers;

// Uses official ILoadingIndicatorProvider hooks for long-running action feedback.
public sealed class LoadingIndicatorLifecycleController : WindowController {
    private readonly Dictionary<ActionBase, string> actionReasons = new();

    [ActivatorUtilitiesConstructor]
    public LoadingIndicatorLifecycleController(IServiceProvider serviceProvider) : this() {
        ServiceProvider = serviceProvider;
    }

    public LoadingIndicatorLifecycleController() {
    }

    private IServiceProvider ServiceProvider { get; }

    protected override void OnActivated() {
        base.OnActivated();
        SubscribeActions();
    }

    protected override void OnDeactivated() {
        foreach(var entry in actionReasons.Keys.ToList()) {
            entry.Executing -= Action_Executing;
            entry.Executed -= Action_Executed;
        }
        actionReasons.Clear();
        base.OnDeactivated();
    }

    private void SubscribeActions() {
        if(Frame is null) {
            return;
        }

        foreach(var controller in Frame.Controllers) {
            if(controller is not Controller frameController) {
                continue;
            }

            foreach(var action in frameController.Actions) {
                if(actionReasons.ContainsKey(action)) {
                    continue;
                }

                var reason = $"glass-action:{action.Id}";
                actionReasons[action] = reason;
                action.Executing += Action_Executing;
                action.Executed += Action_Executed;
            }
        }
    }

    private void Action_Executing(object sender, CancelEventArgs e) {
        if(sender is not ActionBase action || ServiceProvider is null) {
            return;
        }

        var provider = ServiceProvider.GetService<ILoadingIndicatorProvider>();
        if(provider is null || !actionReasons.TryGetValue(action, out var reason)) {
            return;
        }
        provider.Hold(reason);
    }

    private void Action_Executed(object sender, ActionBaseEventArgs e) {
        if(sender is not ActionBase action || ServiceProvider is null) {
            return;
        }

        var provider = ServiceProvider.GetService<ILoadingIndicatorProvider>();
        if(provider is null || !actionReasons.TryGetValue(action, out var reason)) {
            return;
        }
        provider.Release(reason);
    }
}
