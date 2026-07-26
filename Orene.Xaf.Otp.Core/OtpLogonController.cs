using DevExpress.ExpressApp;
using DevExpress.ExpressApp.SystemModule;

namespace Orene.Xaf.Otp;

/// <summary>
/// Keeps the shared logon view coherent across the two steps: relabels the accept action, and
/// restores the password that the hidden editor drops on the second submit.
/// </summary>
public class OtpLogonController : ObjectViewController<DetailView, OtpLogonParameters> {
    private LogonController? logonController;

    /// <summary>Accept-action caption while collecting the password.</summary>
    public static string PasswordStepCaption { get; set; } = "Log In";

    /// <summary>Accept-action caption while collecting the code.</summary>
    public static string OtpStepCaption { get; set; } = "Submit OTP";

    protected override void OnActivated() {
        base.OnActivated();
        if(ObjectSpace != null) {
            ObjectSpace.ObjectChanged += ObjectSpace_ObjectChanged;
        }
        logonController = Frame.GetController<LogonController>();
        if(logonController != null) {
            logonController.AcceptAction.Executing += AcceptAction_Executing;
        }
        UpdateActions();
    }

    protected override void OnDeactivated() {
        if(ObjectSpace != null) {
            ObjectSpace.ObjectChanged -= ObjectSpace_ObjectChanged;
        }
        if(logonController != null) {
            logonController.AcceptAction.Executing -= AcceptAction_Executing;
            logonController = null;
        }
        base.OnDeactivated();
    }

    private void ObjectSpace_ObjectChanged(object? sender, ObjectChangedEventArgs e) {
        if(ReferenceEquals(e.Object, View?.CurrentObject)
            && string.Equals(e.PropertyName, nameof(OtpLogonParameters.IsOtpStep), StringComparison.Ordinal)) {
            UpdateActions();
        }
    }

    private void AcceptAction_Executing(object? sender, System.ComponentModel.CancelEventArgs e) {
        if(View?.CurrentObject is not OtpLogonParameters logonParameters) {
            return;
        }

        if(logonParameters.IsOtpStep
            && string.IsNullOrWhiteSpace(logonParameters.Password)
            && !string.IsNullOrWhiteSpace(logonParameters.CachedPassword)) {
            // The password editor is hidden on the OTP step, so restore it before submit.
            logonParameters.Password = logonParameters.CachedPassword;
        }
    }

    private void UpdateActions() {
        var activeLogonController = logonController ?? Frame.GetController<LogonController>();
        if(activeLogonController == null) {
            return;
        }

        activeLogonController.AcceptAction.Caption =
            View?.CurrentObject is OtpLogonParameters { IsOtpStep: true }
                ? OtpStepCaption
                : PasswordStepCaption;
    }
}
