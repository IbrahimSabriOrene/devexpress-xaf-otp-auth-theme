using DevExpress.ExpressApp;
using DevExpress.ExpressApp.SystemModule;
using DevexpressXAFBlazorOtp.Module.Authentication;

namespace DevexpressXAFBlazorOtp.Module.Controllers;

public class OtpLogonController : ObjectViewController<DetailView, AuthenticationOtpLogonParameters> {
    private LogonController logonController;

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

    private void ObjectSpace_ObjectChanged(object sender, ObjectChangedEventArgs e) {
        if(ReferenceEquals(e.Object, View?.CurrentObject)
            && string.Equals(e.PropertyName, nameof(AuthenticationOtpLogonParameters.IsOtpStep), StringComparison.Ordinal)) {
            UpdateActions();
        }
    }

    private void AcceptAction_Executing(object sender, System.ComponentModel.CancelEventArgs e) {
        if(View?.CurrentObject is not AuthenticationOtpLogonParameters logonParameters) {
            return;
        }

        if(logonParameters.IsOtpStep
            && string.IsNullOrWhiteSpace(logonParameters.Password)
            && !string.IsNullOrWhiteSpace(logonParameters.CachedPassword)) {
            // The password editor is hidden on OTP step, so restore cached password before submit.
            logonParameters.Password = logonParameters.CachedPassword;
        }
    }

    private void UpdateActions() {
        if(View?.CurrentObject is not AuthenticationOtpLogonParameters logonParameters) {
            var defaultLogonController = Frame.GetController<LogonController>();
            if(defaultLogonController != null) {
                defaultLogonController.AcceptAction.Caption = "Log In";
            }
            return;
        }

        var activeLogonController = logonController ?? Frame.GetController<LogonController>();
        if(activeLogonController != null) {
            activeLogonController.AcceptAction.Caption = logonParameters.IsOtpStep ? "Submit OTP" : "Log In";
        }
    }
}
