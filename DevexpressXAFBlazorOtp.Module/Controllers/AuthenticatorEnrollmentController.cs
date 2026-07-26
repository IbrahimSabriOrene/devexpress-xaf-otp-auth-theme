using System.Linq;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Actions;
using DevExpress.ExpressApp.Editors;
using DevExpress.Persistent.Base;
using DevexpressXAFBlazorOtp.Authenticator.BusinessObjects;
using DevexpressXAFBlazorOtp.Authenticator.NonPersistentObjects;
using DevexpressXAFBlazorOtp.Authenticator.Totp;
using DevexpressXAFBlazorOtp.Module.BusinessObjects;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;

namespace DevexpressXAFBlazorOtp.Module.Controllers;

// Adds "Set Up Authenticator App" / "Disable Authenticator App" actions to the
// ApplicationUser Detail View. Lives in this project (rather than in
// DevexpressXAFBlazorOtp.Authenticator) because it needs ApplicationUser, which this
// project owns; DevexpressXAFBlazorOtp.Authenticator has no dependency back on this project.
public class AuthenticatorEnrollmentController : ObjectViewController<DetailView, ApplicationUser> {
    private const string DataProtectionPurpose = "DevexpressXAFBlazorOtp.Authenticator.TotpSecret";
    private const string Issuer = "DevexpressXAFBlazorOtp";

    private readonly PopupWindowShowAction setupAction;
    private readonly SimpleAction disableAction;

    public AuthenticatorEnrollmentController() {
        setupAction = new PopupWindowShowAction(this, "SetUpAuthenticatorApp", PredefinedCategory.Edit) {
            Caption = "Set Up Authenticator App",
        };
        setupAction.CustomizePopupWindowParams += SetupAction_CustomizePopupWindowParams;
        setupAction.Execute += SetupAction_Execute;

        disableAction = new SimpleAction(this, "DisableAuthenticatorApp", PredefinedCategory.Edit) {
            Caption = "Disable Authenticator App",
        };
        disableAction.Execute += DisableAction_Execute;
    }

    private ApplicationUser CurrentUser => View?.CurrentObject as ApplicationUser;

    protected override void OnActivated() {
        base.OnActivated();
        if(ObjectSpace != null) {
            ObjectSpace.ObjectChanged += ObjectSpace_ObjectChanged;
        }
        UpdateActionState();
    }

    protected override void OnDeactivated() {
        if(ObjectSpace != null) {
            ObjectSpace.ObjectChanged -= ObjectSpace_ObjectChanged;
        }
        base.OnDeactivated();
    }

    private void ObjectSpace_ObjectChanged(object sender, ObjectChangedEventArgs e) {
        if(ReferenceEquals(e.Object, CurrentUser) && string.Equals(e.PropertyName, nameof(ApplicationUser.OtpType), StringComparison.Ordinal)) {
            UpdateActionState();
        }
    }

    private void UpdateActionState() {
        bool isEnrolled = CurrentUser?.OtpType == OtpType.Authenticator;
        setupAction.Active["AlreadyEnrolled"] = !isEnrolled;
        disableAction.Active["NotEnrolled"] = isEnrolled;
    }

    private void SetupAction_CustomizePopupWindowParams(object sender, CustomizePopupWindowParamsEventArgs e) {
        var user = CurrentUser;
        if(user == null) {
            return;
        }

        var secret = TotpSecretGenerator.Generate();
        var secretBase32 = Base32.Encode(secret);
        var provisioningUri = ProvisioningUriBuilder.Build(Issuer, user.UserName, secret);

        var enrollmentObjectSpace = Application.CreateObjectSpace(typeof(AuthenticatorEnrollment));
        var enrollment = enrollmentObjectSpace.CreateObject<AuthenticatorEnrollment>();
        enrollment.QrCodeImage = QrCodeImageRenderer.RenderPng(provisioningUri);
        enrollment.ManualEntryKey = secretBase32;
        enrollment.PendingSecretBase32 = secretBase32;

        var detailView = Application.CreateDetailView(enrollmentObjectSpace, enrollment);
        detailView.ViewEditMode = ViewEditMode.Edit;
        e.View = detailView;
    }

    private void SetupAction_Execute(object sender, PopupWindowShowActionExecuteEventArgs e) {
        if(e.PopupWindowViewCurrentObject is not AuthenticatorEnrollment enrollment) {
            return;
        }

        var secret = Base32.Decode(enrollment.PendingSecretBase32);
        var validation = TotpGenerator.ValidateCode(secret, enrollment.VerificationCode, DateTimeOffset.UtcNow);
        if(!validation.IsValid) {
            e.CanCloseWindow = false;
            // UserFriendlyException is the mechanism that actually surfaces here. Application
            // .ShowViewStrategy.ShowMessage does NOT work from inside a popup window's action:
            // XAF Blazor renders notifications on the main window template, which the modal
            // covers, so the message never reaches the user (verified - nothing rendered).
            // Known wart: the throw leaves XAF's global loading panel briefly parked over the
            // QR code.
            throw new UserFriendlyException("That code didn't match. Check your authenticator app and try again.");
        }

        var user = CurrentUser;
        if(user == null) {
            return;
        }

        var dataProtectionProvider = ObjectSpace.ServiceProvider.GetRequiredService<IDataProtectionProvider>();
        var protector = dataProtectionProvider.CreateProtector(DataProtectionPurpose);

        // Replace any prior enrollment for this user.
        foreach(var existing in ObjectSpace.GetObjectsQuery<UserTotpCredential>().Where(c => c.UserId == user.ID).ToList()) {
            ObjectSpace.Delete(existing);
        }
        foreach(var existingCode in ObjectSpace.GetObjectsQuery<UserTotpRecoveryCode>().Where(c => c.UserId == user.ID).ToList()) {
            ObjectSpace.Delete(existingCode);
        }

        var credential = ObjectSpace.CreateObject<UserTotpCredential>();
        credential.UserId = user.ID;
        credential.EncryptedSecret = protector.Protect(enrollment.PendingSecretBase32);
        credential.IsConfirmed = true;
        credential.CreatedOnUtc = DateTime.UtcNow;
        credential.LastUsedStepUtc = validation.MatchedStep.HasValue
            ? DateTimeOffset.FromUnixTimeSeconds(validation.MatchedStep.Value * TotpGenerator.DefaultTimeStepSeconds).UtcDateTime
            : null;

        var recoveryCodes = RecoveryCodeGenerator.GenerateBatch();
        foreach(var code in recoveryCodes) {
            var recoveryCode = ObjectSpace.CreateObject<UserTotpRecoveryCode>();
            recoveryCode.UserId = user.ID;
            recoveryCode.CodeHash = RecoveryCodeHasher.Hash(code);
            recoveryCode.CreatedOnUtc = DateTime.UtcNow;
        }

        user.OtpType = OtpType.Authenticator;
        ObjectSpace.CommitChanges();

        var displayObjectSpace = Application.CreateObjectSpace(typeof(AuthenticatorRecoveryCodesDisplay));
        var display = displayObjectSpace.CreateObject<AuthenticatorRecoveryCodesDisplay>();
        display.RecoveryCodesText = string.Join(Environment.NewLine, recoveryCodes);
        var recoveryView = Application.CreateDetailView(displayObjectSpace, display);
        recoveryView.ViewEditMode = ViewEditMode.View;
        e.ShowViewParameters.CreatedView = recoveryView;
        e.ShowViewParameters.TargetWindow = TargetWindow.NewModalWindow;

        UpdateActionState();
    }

    private void DisableAction_Execute(object sender, SimpleActionExecuteEventArgs e) {
        var user = CurrentUser;
        if(user == null) {
            return;
        }

        foreach(var existing in ObjectSpace.GetObjectsQuery<UserTotpCredential>().Where(c => c.UserId == user.ID).ToList()) {
            ObjectSpace.Delete(existing);
        }
        foreach(var existingCode in ObjectSpace.GetObjectsQuery<UserTotpRecoveryCode>().Where(c => c.UserId == user.ID).ToList()) {
            ObjectSpace.Delete(existingCode);
        }

        user.OtpType = OtpType.NA;
        ObjectSpace.CommitChanges();
        UpdateActionState();
    }
}
