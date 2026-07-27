using System.Linq;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Actions;
using DevExpress.ExpressApp.Editors;
using DevExpress.ExpressApp.Security;
using DevExpress.Persistent.Base;
using DevExpress.Persistent.BaseImpl.EF.PermissionPolicy;
using Orene.Xaf.Otp;
using Orene.Xaf.Otp.Authenticator.BusinessObjects;
using Orene.Xaf.Otp.Authenticator.NonPersistentObjects;
using Orene.Xaf.Otp.Authenticator.Totp;
using DevexpressXAFBlazorOtp.Module.BusinessObjects;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;

namespace DevexpressXAFBlazorOtp.Module.Controllers;

// Adds "Set Up Authenticator App" / "Regenerate Recovery Codes" / "Disable Authenticator App"
// actions to the ApplicationUser Detail View. Lives in this project (rather than in
// Orene.Xaf.Otp.Authenticator) because it needs ApplicationUser, which this
// project owns; Orene.Xaf.Otp.Authenticator has no dependency back on this project.
//
// Enrolling is deliberately self-service only. This Detail View is reachable for any user an
// administrator can open, so without the check below an administrator could bind a TOTP secret
// they control to somebody else's account and read that account's recovery codes off the
// confirmation popup — a credential handover that would leave no trace. Disabling stays open to
// administrators, because it is the only way back for a user who has lost both their device and
// their recovery codes.
public class AuthenticatorEnrollmentController : ObjectViewController<DetailView, ApplicationUser> {
    private const string Issuer = "DevexpressXAFBlazorOtp";

    private readonly PopupWindowShowAction setupAction;
    private readonly SimpleAction regenerateRecoveryCodesAction;
    private readonly SimpleAction disableAction;

    public AuthenticatorEnrollmentController() {
        setupAction = new PopupWindowShowAction(this, "SetUpAuthenticatorApp", PredefinedCategory.Edit) {
            Caption = "Set Up Authenticator App",
        };
        setupAction.CustomizePopupWindowParams += SetupAction_CustomizePopupWindowParams;
        setupAction.Execute += SetupAction_Execute;

        regenerateRecoveryCodesAction = new SimpleAction(this, "RegenerateRecoveryCodes", PredefinedCategory.Edit) {
            Caption = "Regenerate Recovery Codes",
            // Regenerating invalidates whatever the user has written down, so make them say so.
            ConfirmationMessage = "This replaces your existing recovery codes. Any code you have "
                + "already saved will stop working. Continue?",
        };
        regenerateRecoveryCodesAction.Execute += RegenerateRecoveryCodesAction_Execute;

        disableAction = new SimpleAction(this, "DisableAuthenticatorApp", PredefinedCategory.Edit) {
            Caption = "Disable Authenticator App",
            ConfirmationMessage = "This removes the authenticator enrollment and all recovery "
                + "codes for this account. Continue?",
        };
        disableAction.Execute += DisableAction_Execute;
    }

    private ApplicationUser CurrentUser => View?.CurrentObject as ApplicationUser;

    // Resolved through DI rather than the SecuritySystem static members, which XAF0035 flags as
    // unsafe in Blazor: those statics are backed by one ambient value, and a Blazor server
    // process interleaves circuits belonging to different users through it.
    private object SecurityUser =>
        Application?.ServiceProvider?.GetService<ISecurityStrategyBase>()?.User;

    private bool IsViewingOwnRecord =>
        SecurityUser is ApplicationUser signedInUser
        && CurrentUser != null
        && signedInUser.ID == CurrentUser.ID;

    private bool IsCurrentUserAdministrator =>
        SecurityUser is PermissionPolicyUser signedInUser
        && signedInUser.Roles.Any(role => role.IsAdministrative);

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
        bool isSelf = IsViewingOwnRecord;

        setupAction.Active["AlreadyEnrolled"] = !isEnrolled;
        setupAction.Active["SelfServiceOnly"] = isSelf;

        regenerateRecoveryCodesAction.Active["NotEnrolled"] = isEnrolled;
        regenerateRecoveryCodesAction.Active["SelfServiceOnly"] = isSelf;

        disableAction.Active["NotEnrolled"] = isEnrolled;
        disableAction.Active["SelfOrAdministrator"] = isSelf || IsCurrentUserAdministrator;

        if(isEnrolled && isSelf) {
            // Surfaced on the caption rather than as its own read-only field: the count only
            // matters at the moment you are deciding whether to regenerate.
            regenerateRecoveryCodesAction.Caption =
                $"Regenerate Recovery Codes ({CountUnusedRecoveryCodes()} left)";
        }
    }

    private int CountUnusedRecoveryCodes() {
        var user = CurrentUser;
        return user == null
            ? 0
            : ObjectSpace.GetObjectsQuery<UserTotpRecoveryCode>().Count(c => c.UserId == user.ID && !c.IsUsed);
    }

    private void SetupAction_CustomizePopupWindowParams(object sender, CustomizePopupWindowParamsEventArgs e) {
        var user = CurrentUser;
        if(user == null || !IsViewingOwnRecord) {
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

        var user = CurrentUser;
        // Re-checked on execute, not only when the popup was built: Active state decides what
        // the UI offers, it does not police what arrives.
        if(user == null || !IsViewingOwnRecord) {
            e.CanCloseWindow = false;
            throw new UserFriendlyException("You can only set up an authenticator app on your own account.");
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

        var dataProtectionProvider = ObjectSpace.ServiceProvider.GetRequiredService<IDataProtectionProvider>();
        // Must be the same purpose the verification path uses — see TotpDataProtection.Purpose,
        // which is the single definition precisely so enrollment and verification cannot drift.
        var protector = dataProtectionProvider.CreateProtector(TotpDataProtection.Purpose);

        // Replace any prior enrollment for this user.
        DeleteEnrollment(user);

        var credential = ObjectSpace.CreateObject<UserTotpCredential>();
        credential.UserId = user.ID;
        credential.EncryptedSecret = protector.Protect(enrollment.PendingSecretBase32);
        credential.IsConfirmed = true;
        credential.CreatedOnUtc = DateTime.UtcNow;
        credential.LastUsedStepUtc = validation.MatchedStep.HasValue
            ? DateTimeOffset.FromUnixTimeSeconds(validation.MatchedStep.Value * TotpGenerator.DefaultTimeStepSeconds).UtcDateTime
            : null;

        var recoveryCodes = IssueRecoveryCodes(user);

        user.OtpType = OtpType.Authenticator;
        ObjectSpace.CommitChanges();

        ShowRecoveryCodes(e.ShowViewParameters, recoveryCodes);
        UpdateActionState();
    }

    private void RegenerateRecoveryCodesAction_Execute(object sender, SimpleActionExecuteEventArgs e) {
        var user = CurrentUser;
        if(user == null || !IsViewingOwnRecord) {
            throw new UserFriendlyException("You can only regenerate recovery codes on your own account.");
        }

        var recoveryCodes = IssueRecoveryCodes(user);
        ObjectSpace.CommitChanges();

        ShowRecoveryCodes(e.ShowViewParameters, recoveryCodes);
        UpdateActionState();
    }

    private void DisableAction_Execute(object sender, SimpleActionExecuteEventArgs e) {
        var user = CurrentUser;
        if(user == null || !(IsViewingOwnRecord || IsCurrentUserAdministrator)) {
            throw new UserFriendlyException("You are not allowed to disable this account's authenticator app.");
        }

        DeleteEnrollment(user);
        user.OtpType = OtpType.NA;
        ObjectSpace.CommitChanges();
        UpdateActionState();
    }

    // Drops the credential and every recovery code, used or not. Deliberately does not commit:
    // callers pair it with the rest of their change so a half-applied enrollment — a deleted
    // credential with OtpType still set to Authenticator, which locks the user out — cannot be
    // left behind by a failure in between.
    private void DeleteEnrollment(ApplicationUser user) {
        foreach(var existing in ObjectSpace.GetObjectsQuery<UserTotpCredential>().Where(c => c.UserId == user.ID).ToList()) {
            ObjectSpace.Delete(existing);
        }
        DeleteRecoveryCodes(user);
    }

    private void DeleteRecoveryCodes(ApplicationUser user) {
        foreach(var existingCode in ObjectSpace.GetObjectsQuery<UserTotpRecoveryCode>().Where(c => c.UserId == user.ID).ToList()) {
            ObjectSpace.Delete(existingCode);
        }
    }

    // Replaces the user's whole set of codes and returns the plaintext, which exists only for
    // the length of this call and the popup it feeds — only hashes reach the database.
    private IReadOnlyList<string> IssueRecoveryCodes(ApplicationUser user) {
        DeleteRecoveryCodes(user);

        var recoveryCodes = RecoveryCodeGenerator.GenerateBatch();
        foreach(var code in recoveryCodes) {
            var recoveryCode = ObjectSpace.CreateObject<UserTotpRecoveryCode>();
            recoveryCode.UserId = user.ID;
            recoveryCode.CodeHash = OtpSecretHasher.Hash(code);
            recoveryCode.CreatedOnUtc = DateTime.UtcNow;
        }
        return recoveryCodes;
    }

    private void ShowRecoveryCodes(ShowViewParameters showViewParameters, IReadOnlyList<string> recoveryCodes) {
        var displayObjectSpace = Application.CreateObjectSpace(typeof(AuthenticatorRecoveryCodesDisplay));
        var display = displayObjectSpace.CreateObject<AuthenticatorRecoveryCodesDisplay>();
        display.RecoveryCodesText = string.Join(Environment.NewLine, recoveryCodes);
        var recoveryView = Application.CreateDetailView(displayObjectSpace, display);
        recoveryView.ViewEditMode = ViewEditMode.View;
        showViewParameters.CreatedView = recoveryView;
        showViewParameters.TargetWindow = TargetWindow.NewModalWindow;
    }
}
