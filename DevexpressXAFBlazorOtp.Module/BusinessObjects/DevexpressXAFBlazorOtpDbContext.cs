using DevExpress.ExpressApp.EFCore.Updating;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using DevExpress.Persistent.BaseImpl.EF.PermissionPolicy;
using DevExpress.Persistent.BaseImpl.EF;
using DevExpress.ExpressApp.Design;
using DevExpress.ExpressApp.EFCore.DesignTime;

namespace DevexpressXAFBlazorOtp.Module.BusinessObjects;

// This code allows our Model Editor to get relevant EF Core metadata at design time.
// For details, please refer to https://supportcenter.devexpress.com/ticket/details/t933891/core-prerequisites-for-design-time-model-editor-with-entity-framework-core-data-model.
public class DevexpressXAFBlazorOtpContextInitializer : DbContextTypesInfoInitializerBase {
    protected override DbContext CreateDbContext() {
        var optionsBuilder = new DbContextOptionsBuilder<DevexpressXAFBlazorOtpEFCoreDbContext>()
            .UseNpgsql(";")
            .UseChangeTrackingProxies()
            .UseObjectSpaceLinkProxies();
        return new DevexpressXAFBlazorOtpEFCoreDbContext(optionsBuilder.Options);
    }
}
//This factory creates DbContext for design-time services. For example, it is required for database migration.
public class DevexpressXAFBlazorOtpDesignTimeDbContextFactory : IDesignTimeDbContextFactory<DevexpressXAFBlazorOtpEFCoreDbContext> {
    public DevexpressXAFBlazorOtpEFCoreDbContext CreateDbContext(string[] args) {
        throw new InvalidOperationException("Make sure that the database connection string and connection provider are correct. After that, uncomment the code below and remove this exception.");
        //var optionsBuilder = new DbContextOptionsBuilder<DevexpressXAFBlazorOtpEFCoreDbContext>();
        //optionsBuilder.UseSqlServer("Integrated Security=SSPI;Data Source=(localdb)\\mssqllocaldb;Initial Catalog=DevexpressXAFBlazorOtp");
        //optionsBuilder.UseChangeTrackingProxies();
        //optionsBuilder.UseObjectSpaceLinkProxies();
        //return new DevexpressXAFBlazorOtpEFCoreDbContext(optionsBuilder.Options);
    }
}
[TypesInfoInitializer(typeof(DevexpressXAFBlazorOtpContextInitializer))]
public class DevexpressXAFBlazorOtpEFCoreDbContext : DbContext {
    public DevexpressXAFBlazorOtpEFCoreDbContext(DbContextOptions<DevexpressXAFBlazorOtpEFCoreDbContext> options) : base(options) {
    }
    //public DbSet<ModuleInfo> ModulesInfo { get; set; }
    public DbSet<ModelDifference> ModelDifferences { get; set; }
    public DbSet<ModelDifferenceAspect> ModelDifferenceAspects { get; set; }
    public DbSet<PermissionPolicyRole> Roles { get; set; }
    public DbSet<DevexpressXAFBlazorOtp.Module.BusinessObjects.ApplicationUser> Users { get; set; }
    public DbSet<DevexpressXAFBlazorOtp.Module.BusinessObjects.ApplicationUserLoginInfo> UserLoginsInfo { get; set; }
    // Pinned to the "TwoFactorAuths" table by [Table] on the entity, so moving the type into
    // the Orene.Xaf.Otp.EmailSms package leaves the existing schema untouched.
    public DbSet<Orene.Xaf.Otp.EmailSms.BusinessObjects.TwoFactorAuth> TwoFactorAuths { get; set; }
    public DbSet<Orene.Xaf.Otp.Authenticator.BusinessObjects.UserTotpCredential> UserTotpCredentials { get; set; }
    public DbSet<Orene.Xaf.Otp.Authenticator.BusinessObjects.UserTotpRecoveryCode> UserTotpRecoveryCodes { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder) {
        base.OnModelCreating(modelBuilder);
        modelBuilder.UseDeferredDeletion(this);
        modelBuilder.UseOptimisticLock();
        modelBuilder.SetOneToManyAssociationDeleteBehavior(DeleteBehavior.SetNull, DeleteBehavior.Cascade);
        modelBuilder.HasChangeTrackingStrategy(ChangeTrackingStrategy.ChangingAndChangedNotificationsWithOriginalValues);
        modelBuilder.UsePropertyAccessMode(PropertyAccessMode.PreferFieldDuringConstruction);
        modelBuilder.Entity<DevexpressXAFBlazorOtp.Module.BusinessObjects.ApplicationUserLoginInfo>(b => {
            b.HasIndex(nameof(DevExpress.ExpressApp.Security.ISecurityUserLoginInfo.LoginProviderName), nameof(DevExpress.ExpressApp.Security.ISecurityUserLoginInfo.ProviderUserKey)).IsUnique();
        });
        modelBuilder.Entity<Orene.Xaf.Otp.Authenticator.BusinessObjects.UserTotpCredential>(b => {
            b.HasIndex(nameof(Orene.Xaf.Otp.Authenticator.BusinessObjects.UserTotpCredential.UserId)).IsUnique();
        });
        // Both of these are looked up by UserId on every sign-in that uses the factor, and
        // neither table is ever pruned, so without an index the scan cost grows with history.
        // Not unique: a user accumulates many issued codes and holds ten recovery codes.
        modelBuilder.Entity<Orene.Xaf.Otp.EmailSms.BusinessObjects.TwoFactorAuth>(b => {
            b.HasIndex(nameof(Orene.Xaf.Otp.EmailSms.BusinessObjects.TwoFactorAuth.UserId));
        });
        modelBuilder.Entity<Orene.Xaf.Otp.Authenticator.BusinessObjects.UserTotpRecoveryCode>(b => {
            b.HasIndex(nameof(Orene.Xaf.Otp.Authenticator.BusinessObjects.UserTotpRecoveryCode.UserId));
        });
        modelBuilder.Entity<ModelDifference>()
            .HasMany(t => t.Aspects)
            .WithOne(t => t.Owner)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
