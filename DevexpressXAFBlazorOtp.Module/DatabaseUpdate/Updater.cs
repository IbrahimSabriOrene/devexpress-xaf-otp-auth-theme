using DevExpress.ExpressApp;
using DevExpress.Data.Filtering;
using DevExpress.Persistent.Base;
using DevExpress.ExpressApp.Updating;
using DevExpress.ExpressApp.Security;
using DevExpress.ExpressApp.SystemModule;
using DevExpress.ExpressApp.MultiTenancy;
using DevExpress.ExpressApp.EF;
using DevExpress.Persistent.BaseImpl.EF;
using DevExpress.Persistent.BaseImpl.EF.MultiTenancy;
using DevExpress.Persistent.BaseImpl.EF.PermissionPolicy;
using DevexpressXAFBlazorOtp.Module.BusinessObjects;
using Orene.Xaf.Otp.Authenticator.BusinessObjects;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DevexpressXAFBlazorOtp.Module.DatabaseUpdate;

// For more typical usage scenarios, be sure to check out https://docs.devexpress.com/eXpressAppFramework/DevExpress.ExpressApp.Updating.ModuleUpdater
public class Updater : ModuleUpdater {
    public Updater(IObjectSpace objectSpace, Version currentDBVersion) :
        base(objectSpace, currentDBVersion) {
    }
    public override void UpdateDatabaseAfterUpdateSchema() {
        base.UpdateDatabaseAfterUpdateSchema();
        //string name = "MyName";
        //EntityObject1 theObject = ObjectSpace.FirstOrDefault<EntityObject1>(u => u.Name == name);
        //if(theObject == null) {
        //    theObject = ObjectSpace.CreateObject<EntityObject1>();
        //    theObject.Name = name;
        //}
        if (!ObjectSpace.CanInstantiate(typeof(ApplicationUser))) {
            return;
        }

#if !RELEASE
        if (TenantName == null) {
            _ = CreateTenant("company1.com", "DevexpressOTP_company1");
            _ = CreateTenant("company2.com", "DevexpressOTP_company2");
            ObjectSpace.CommitChanges();
        }
#endif

        // The code below creates users and roles for testing purposes only.
        // In production code, you can create users and assign roles to them automatically, as described in the following help topic:
        // https://docs.devexpress.com/eXpressAppFramework/119064/data-security-and-safety/security-system/authentication
#if !RELEASE
        // If a role doesn't exist in the database, create this role
        var adminRole = CreateAdminRole();

        UserManager userManager = ObjectSpace.ServiceProvider.GetRequiredService<UserManager>();

        if (TenantName != null) {
            var defaultRole = CreateDefaultRole();

            string userName = $"User@{TenantName}";
            var existingUser = userManager.FindUserByName<ApplicationUser>(ObjectSpace, userName);
            // If a user named 'userName' doesn't exist in the database, create this user
            if(existingUser == null) {
                // Set a password if the standard authentication type is used
                string EmptyPassword = "";
                _ = userManager.CreateUser<ApplicationUser>(ObjectSpace, userName, EmptyPassword, (user) => {
                    // Add the Users role to the user
                    user.Roles.Add(defaultRole);
                    user.OtpType = OtpType.Sms;
                });
            }
            else {
                existingUser.OtpType = OtpType.Sms;
            }
        }

        string adminUserName = TenantName != null ? $"Admin@{TenantName}" : "Admin";
        // The host super administrator cannot use OTP: TwoFactorAuth is a tenant-only type and
        // is not part of the host database's service DbContext. See the OTP guard in Startup.cs.
        var adminOtpType = TenantName != null ? OtpType.Sms : OtpType.NA;
        var existingAdminUser = userManager.FindUserByName<ApplicationUser>(ObjectSpace, adminUserName);
        if(existingAdminUser == null) {
            // Set a password if the standard authentication type is used
            string EmptyPassword = "";
            _ = userManager.CreateUser<ApplicationUser>(ObjectSpace, adminUserName, EmptyPassword, (user) => {
                // Add the Administrators role to the user
                user.Roles.Add(adminRole);
                user.OtpType = adminOtpType;
            });
        }
        else {
            existingAdminUser.OtpType = adminOtpType;
        }

        ObjectSpace.CommitChanges(); //This line persists created object(s).
#endif
    }
    public override void UpdateDatabaseBeforeUpdateSchema() {
        base.UpdateDatabaseBeforeUpdateSchema();
    }
    private Tenant CreateTenant(string tenantName, string databaseName) {
        var tenant = ObjectSpace.FirstOrDefault<Tenant>(t => t.Name == tenantName);
        if (tenant == null) {
            tenant = ObjectSpace.CreateObject<Tenant>();
            tenant.Name = tenantName;
            var baseConnectionString = ObjectSpace.ServiceProvider
                .GetRequiredService<IConfiguration>().GetConnectionString("ConnectionString");
            ArgumentException.ThrowIfNullOrEmpty(baseConnectionString);
            var builder = new NpgsqlConnectionStringBuilder(baseConnectionString) { Database = databaseName };
            tenant.ConnectionString = builder.ConnectionString;
        }
        return tenant;
    }
    private PermissionPolicyRole CreateAdminRole() {
        PermissionPolicyRole adminRole = ObjectSpace.FirstOrDefault<PermissionPolicyRole>(r => r.Name == "Administrators");
        if(adminRole == null) {
            adminRole = ObjectSpace.CreateObject<PermissionPolicyRole>();
            adminRole.Name = "Administrators";
            adminRole.IsAdministrative = true;
        }
        return adminRole;
    }
    private PermissionPolicyRole CreateDefaultRole() {
        PermissionPolicyRole defaultRole = ObjectSpace.FirstOrDefault<PermissionPolicyRole>(role => role.Name == "Default");
        if(defaultRole == null) {
            defaultRole = ObjectSpace.CreateObject<PermissionPolicyRole>();
            defaultRole.Name = "Default";

            defaultRole.AddObjectPermissionFromLambda<ApplicationUser>(SecurityOperations.Read, cm => cm.ID == (Guid)CurrentUserIdOperator.CurrentUserId(), SecurityPermissionState.Allow);
            defaultRole.AddNavigationPermission(@"Application/NavigationItems/Items/Default/Items/MyDetails", SecurityPermissionState.Allow);
            defaultRole.AddMemberPermissionFromLambda<ApplicationUser>(SecurityOperations.Write, "ChangePasswordOnFirstLogon", cm => cm.ID == (Guid)CurrentUserIdOperator.CurrentUserId(), SecurityPermissionState.Allow);
            defaultRole.AddMemberPermissionFromLambda<ApplicationUser>(SecurityOperations.Write, "StoredPassword", cm => cm.ID == (Guid)CurrentUserIdOperator.CurrentUserId(), SecurityPermissionState.Allow);
            defaultRole.AddTypePermissionsRecursively<PermissionPolicyRole>(SecurityOperations.Read, SecurityPermissionState.Deny);
            defaultRole.AddObjectPermission<ModelDifference>(SecurityOperations.ReadWriteAccess, "UserId = ToStr(CurrentUserId())", SecurityPermissionState.Allow);
            defaultRole.AddObjectPermission<ModelDifferenceAspect>(SecurityOperations.ReadWriteAccess, "Owner.UserId = ToStr(CurrentUserId())", SecurityPermissionState.Allow);
            defaultRole.AddTypePermissionsRecursively<ModelDifference>(SecurityOperations.Create, SecurityPermissionState.Allow);
            defaultRole.AddTypePermissionsRecursively<ModelDifferenceAspect>(SecurityOperations.Create, SecurityPermissionState.Allow);

            // Self-service authenticator enrollment. Without these a non-administrative user
            // gets the "Set Up Authenticator App" action and a silent failure behind it: the
            // role denies by default, so the secured Object Space refuses the rows the action
            // has to write. Create is granted at type level because an object-level rule cannot
            // scope a row that does not exist yet; every other operation is scoped to the
            // signed-in user's own rows, so one user can never read or clear another's.
            defaultRole.AddTypePermissionsRecursively<UserTotpCredential>(SecurityOperations.Create, SecurityPermissionState.Allow);
            defaultRole.AddObjectPermissionFromLambda<UserTotpCredential>(SecurityOperations.CRUDAccess, c => c.UserId == (Guid)CurrentUserIdOperator.CurrentUserId(), SecurityPermissionState.Allow);
            defaultRole.AddTypePermissionsRecursively<UserTotpRecoveryCode>(SecurityOperations.Create, SecurityPermissionState.Allow);
            defaultRole.AddObjectPermissionFromLambda<UserTotpRecoveryCode>(SecurityOperations.CRUDAccess, c => c.UserId == (Guid)CurrentUserIdOperator.CurrentUserId(), SecurityPermissionState.Allow);
            // The enrollment flow flips OtpType on the user's own record as its last step.
            defaultRole.AddMemberPermissionFromLambda<ApplicationUser>(SecurityOperations.Write, nameof(ApplicationUser.OtpType), cm => cm.ID == (Guid)CurrentUserIdOperator.CurrentUserId(), SecurityPermissionState.Allow);
        }
        return defaultRole;
    }

    Guid? TenantId {
        get {
            return ObjectSpace.ServiceProvider.GetRequiredService<ITenantProvider>().TenantId;
        }
    }
    string TenantName {
        get {
            return ObjectSpace.ServiceProvider.GetRequiredService<ITenantProvider>().TenantName;
        }
    }
}
