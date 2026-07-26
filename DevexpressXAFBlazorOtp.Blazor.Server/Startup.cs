using DevExpress.ExpressApp.Security;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.ApplicationBuilder;
using DevExpress.ExpressApp.Blazor.ApplicationBuilder;
using DevExpress.ExpressApp.Blazor.Services;
using DevExpress.Persistent.Base;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.EntityFrameworkCore;
using DevexpressXAFBlazorOtp.Blazor.Server.Services;
using DevExpress.Persistent.BaseImpl.EF.PermissionPolicy;
using DevExpress.ExpressApp.MultiTenancy;
using Microsoft.Extensions.DependencyInjection;
using DevexpressXAFBlazorOtp.Authenticator.BusinessObjects;
using DevexpressXAFBlazorOtp.Authenticator.Totp;
using DevexpressXAFBlazorOtp.Module.Authentication;
using DevexpressXAFBlazorOtp.Module.BusinessObjects;
using DevexpressXAFBlazorOtp.Module.Utilities;
using Microsoft.AspNetCore.DataProtection;

namespace DevexpressXAFBlazorOtp.Blazor.Server;

public class Startup {
    public Startup(IConfiguration configuration) {
        Configuration = configuration;
    }

    public IConfiguration Configuration { get; }

    // The OTP handlers below turn any failure into a generic ValidationError so the login form
    // never leaks internals to the user. Log the real exception first — without this, causes
    // such as a missing table in the current tenant's database are invisible.
    private static void LogOtpFailure(ValidateUserContext context, ApplicationUser user, Exception exception, string flow) {
        context.ServiceProvider.GetService<ILoggerFactory>()
            ?.CreateLogger(typeof(Startup).FullName!)
            .LogError(exception, "OTP verification ({Flow}) failed for user '{UserName}'.", flow, user.UserName);
    }

    // Handles the OTP step for users whose second factor is an authenticator app (TOTP),
    // as opposed to the Email/Sms flow handled inline in ConfigureServices. Mirrors that
    // flow's shape: first pass flips IsOtpStep and blocks with an empty-text exception;
    // second pass verifies the submitted code (or a one-time recovery code) and clears
    // IsOtpStep on success.
    private static void HandleAuthenticatorOtp(ValidateUserContext context, AuthenticationOtpLogonParameters logonParameters, ApplicationUser user) {
        try {
            var nonSecuredFactory = context.ServiceProvider.GetRequiredService<INonSecuredObjectSpaceFactory>();

            if(!logonParameters.IsOtpStep) {
                using var checkObjectSpace = nonSecuredFactory.CreateNonSecuredObjectSpace(typeof(UserTotpCredential));
                bool isEnrolled = checkObjectSpace.GetObjectsQuery<UserTotpCredential>()
                    .Any(c => c.UserId == user.ID && c.IsConfirmed);
                if(!isEnrolled) {
                    context.ValidationError = new AuthenticationException(
                        user.UserName,
                        "Authenticator app is not set up for this account.");
                    return;
                }

                logonParameters.IsOtpStep = true;
                logonParameters.CachedPassword = logonParameters.Password;
                logonParameters.OtpCode = null;
                // Match the Email/Sms flow: block the first submit without showing an exception text.
                context.ValidationError = new AuthenticationException(user.UserName, string.Empty);
                return;
            }

            using var objectSpace = nonSecuredFactory.CreateNonSecuredObjectSpace(typeof(UserTotpCredential));
            var credential = objectSpace.GetObjectsQuery<UserTotpCredential>()
                .FirstOrDefault(c => c.UserId == user.ID && c.IsConfirmed);
            if(credential == null) {
                context.ValidationError = new AuthenticationException(
                    user.UserName,
                    "Authenticator app is not set up for this account.");
                return;
            }

            var protector = context.ServiceProvider.GetRequiredService<IDataProtectionProvider>()
                .CreateProtector("DevexpressXAFBlazorOtp.Authenticator.TotpSecret");
            var secret = Base32.Decode(protector.Unprotect(credential.EncryptedSecret));

            long? lastAcceptedStep = credential.LastUsedStepUtc.HasValue
                ? new DateTimeOffset(DateTime.SpecifyKind(credential.LastUsedStepUtc.Value, DateTimeKind.Utc)).ToUnixTimeSeconds() / TotpGenerator.DefaultTimeStepSeconds
                : null;

            var validation = TotpGenerator.ValidateCode(secret, logonParameters.OtpCode, DateTimeOffset.UtcNow, lastAcceptedStep: lastAcceptedStep);
            if(validation.IsValid) {
                credential.LastUsedStepUtc = DateTimeOffset.FromUnixTimeSeconds(validation.MatchedStep!.Value * TotpGenerator.DefaultTimeStepSeconds).UtcDateTime;
                objectSpace.CommitChanges();

                logonParameters.IsOtpStep = false;
                logonParameters.OtpCode = null;
                logonParameters.CachedPassword = null;
                return;
            }

            // Fall back to a one-time recovery code.
            using var recoveryObjectSpace = nonSecuredFactory.CreateNonSecuredObjectSpace(typeof(UserTotpRecoveryCode));
            var matchingRecoveryCode = recoveryObjectSpace.GetObjectsQuery<UserTotpRecoveryCode>()
                .Where(c => c.UserId == user.ID && !c.IsUsed)
                .AsEnumerable()
                .FirstOrDefault(c => RecoveryCodeHasher.Verify(logonParameters.OtpCode, c.CodeHash));

            if(matchingRecoveryCode != null) {
                matchingRecoveryCode.IsUsed = true;
                matchingRecoveryCode.UsedOnUtc = DateTime.UtcNow;
                recoveryObjectSpace.CommitChanges();

                logonParameters.IsOtpStep = false;
                logonParameters.OtpCode = null;
                logonParameters.CachedPassword = null;
                return;
            }

            context.ValidationError = new AuthenticationException(
                user.UserName,
                "The verification code is invalid or has expired.");
        }
        catch(Exception ex) {
            LogOtpFailure(context, user, ex, "authenticator");
            context.ValidationError = new AuthenticationException(
                user.UserName,
                "Unable to process authenticator verification. Please try again.");
        }
    }

    private static void ConfigureDatabaseProvider(DbContextOptionsBuilder options, string connectionString, string databaseProvider) {
        if(string.Equals(databaseProvider, "SqlServer", StringComparison.OrdinalIgnoreCase)) {
            options.UseSqlServer(connectionString);
            return;
        }

        options.UseNpgsql(connectionString);
    }

    // This method gets called by the runtime. Use this method to add services to the container.
    // For more information on how to configure your application, visit https://go.microsoft.com/fwlink/?LinkID=398940
    public void ConfigureServices(IServiceCollection services) {
        services.AddSingleton(typeof(Microsoft.AspNetCore.SignalR.HubConnectionHandler<>), typeof(ProxyHubConnectionHandler<>));

        services.AddRazorPages();
        services.AddServerSideBlazor();
        services.AddHttpContextAccessor();
        services.AddScoped<CircuitHandler, CircuitHandlerProxy>();
        services.AddXaf(Configuration, builder => {
            builder.UseApplication<DevexpressXAFBlazorOtpBlazorApplication>();
            builder.Modules
                .AddConditionalAppearance()
                .AddValidation(options => {
                    options.AllowValidationDetailsAccess = false;
                })
                .Add<DevexpressXAFBlazorOtp.Module.DevexpressXAFBlazorOtpModule>()
                .Add<DevexpressXAFBlazorOtpBlazorModule>();

            builder.AddMultiTenancy()
                .WithHostDbContext((serviceProvider, options) => {
                    string connectionString = Configuration.GetConnectionString("ConnectionString");
                    string databaseProvider = Configuration["DatabaseProvider"] ?? "PostgreSql";
#if EASYTEST
                    connectionString = Configuration.GetConnectionString("EasyTestConnectionString");
#endif
                    ConfigureDatabaseProvider(options, connectionString, databaseProvider);
                    options.UseChangeTrackingProxies();
                    options.UseLazyLoadingProxies();
                })
                .WithMultiTenancyModelDifferenceStore(options => {
#if !RELEASE
                    options.UseTenantSpecificModel = false;
#endif
                })
                .WithTenantResolver<TenantByEmailResolver>();

            builder.ObjectSpaceProviders
                .AddSecuredEFCore(options => options.PreFetchReferenceProperties())
                    .WithDbContext<DevexpressXAFBlazorOtp.Module.BusinessObjects.DevexpressXAFBlazorOtpEFCoreDbContext>((serviceProvider, options) => {
                        string connectionString = serviceProvider.GetRequiredService<IConnectionStringProvider>().GetConnectionString();
                        string databaseProvider = Configuration["DatabaseProvider"] ?? "PostgreSql";
                        ConfigureDatabaseProvider(options, connectionString, databaseProvider);
                        options.UseChangeTrackingProxies();
                        options.UseObjectSpaceLinkProxies();
                        options.UseLazyLoadingProxies();
                    })
                .AddNonPersistent();
            builder.Security
                .UseIntegratedMode(options => {
                    options.Lockout.Enabled = true;

                    options.RoleType = typeof(PermissionPolicyRole);
                    // ApplicationUser descends from PermissionPolicyUser and supports the OAuth authentication. For more information, refer to the following topic: https://docs.devexpress.com/eXpressAppFramework/402197
                    // If your application uses PermissionPolicyUser or a custom user type, set the UserType property as follows:
                    options.UserType = typeof(DevexpressXAFBlazorOtp.Module.BusinessObjects.ApplicationUser);
                    // ApplicationUserLoginInfo is only necessary for applications that use the ApplicationUser user type.
                    // If you use PermissionPolicyUser or a custom user type, comment out the following line:
                    options.UserLoginInfoType = typeof(DevexpressXAFBlazorOtp.Module.BusinessObjects.ApplicationUserLoginInfo);
                    options.Events.OnSecurityStrategyCreated += securityStrategy => {
                        // Use the 'PermissionsReloadMode.NoCache' option to load the most recent permissions from the database once
                        // for every DbContext instance when secured data is accessed through this instance for the first time.
                        // Use the 'PermissionsReloadMode.CacheOnFirstAccess' option to reduce the number of database queries.
                        // In this case, permission requests are loaded and cached when secured data is accessed for the first time
                        // and used until the current user logs out.
                        // See the following article for more details: https://docs.devexpress.com/eXpressAppFramework/DevExpress.ExpressApp.Security.SecurityStrategy.PermissionsReloadMode.
                        ((SecurityStrategy)securityStrategy).PermissionsReloadMode = PermissionsReloadMode.NoCache;
                    };
                })
                .AddPasswordAuthentication(options => {
                    options.IsSupportChangePassword = true;
                    options.LogonParametersType = typeof(AuthenticationOtpLogonParameters);
                    options.Events.OnUserValidated += context => {
                        if(context.LogonParameters is not AuthenticationOtpLogonParameters logonParameters) {
                            return;
                        }
                        if(context.User is not ApplicationUser user) {
                            return;
                        }

                        // Host User Interface mode (no tenant resolved, e.g. the 'Admin' super
                        // administrator). The host database is served by XAF's built-in service
                        // DbContext, which only knows Tenant / ModelDifference / ModuleInfo /
                        // PermissionPolicyRole / ApplicationUser / ApplicationUserLoginInfo:
                        // "Modules that register their own persistent types do not work in Host
                        // User Interface mode" (https://docs.devexpress.com/eXpressAppFramework/404436/multitenancy).
                        // TwoFactorAuth and UserTotpCredential are tenant-only types, so there is
                        // no second factor to enforce here.
                        if(context.ServiceProvider.GetService<ITenantProvider>()?.TenantId == null) {
                            return;
                        }

                        if(user.OtpType is OtpType.NA or OtpType.Bypass) {
                            return;
                        }

                        if(user.OtpType == OtpType.Authenticator) {
                            HandleAuthenticatorOtp(context, logonParameters, user);
                            return;
                        }

                        try {
                            var nonSecuredFactory = context.ServiceProvider.GetRequiredService<INonSecuredObjectSpaceFactory>();
                            using var nonSecuredObjectSpace = nonSecuredFactory.CreateNonSecuredObjectSpace(typeof(TwoFactorAuth));
                            var nowUtc = DateTime.UtcNow;

                            var activeOtp = nonSecuredObjectSpace.GetObjectsQuery<TwoFactorAuth>()
                                .Where(x => x.UserId == user.ID && !x.IsUsed && x.ExpireDate > nowUtc)
                                .OrderByDescending(x => x.CreatedOnUtc)
                                .FirstOrDefault();

                            if(logonParameters.IsOtpStep) {
                                if(!string.IsNullOrWhiteSpace(logonParameters.OtpCode)
                                    && activeOtp != null
                                    && OtpHashHelper.Verify(logonParameters.OtpCode, activeOtp.OtpCode)) {
                                    activeOtp.IsUsed = true;
                                    nonSecuredObjectSpace.CommitChanges();
                                    logonParameters.IsOtpStep = false;
                                    logonParameters.OtpCode = null;
                                    logonParameters.CachedPassword = null;
                                    return;
                                }

                                context.ValidationError = new AuthenticationException(
                                    user.UserName,
                                    "The verification code is invalid or has expired.");
                                return;
                            }

                            if(activeOtp == null) {
                                // For demo/tutorial purposes this sample uses a static code.
                                // Replace this with an email/SMS sender in production.
                                const string otpCode = "13579";

                                foreach(var staleOtp in nonSecuredObjectSpace.GetObjectsQuery<TwoFactorAuth>()
                                            .Where(x => x.UserId == user.ID && !x.IsUsed)) {
                                    staleOtp.IsUsed = true;
                                }

                                var newRecord = nonSecuredObjectSpace.CreateObject<TwoFactorAuth>();
                                newRecord.UserId = user.ID;
                                newRecord.OtpCode = OtpHashHelper.Hash(otpCode);
                                newRecord.IsUsed = false;
                                newRecord.CreatedOnUtc = nowUtc;
                                newRecord.ExpireDate = nowUtc.AddMinutes(2);
                                nonSecuredObjectSpace.CommitChanges();
                            }

                            logonParameters.IsOtpStep = true;
                            logonParameters.CachedPassword = logonParameters.Password;
                            logonParameters.OtpCode = null;
                            // Match EpochxInsights behavior: block the first submit without showing an exception text.
                            context.ValidationError = new AuthenticationException(
                                user.UserName,
                                string.Empty);
                        }
                        catch(Exception ex) {
                            LogOtpFailure(context, user, ex, "email/sms");
                            context.ValidationError = new AuthenticationException(
                                user.UserName,
                                "Unable to process OTP verification. Please try again.");
                        }
                    };
                });
        });
        var authentication = services.AddAuthentication(options => {
            options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        });
        authentication.AddCookie(options => {
            options.LoginPath = "/LoginPage";
        });
    }

    // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
    public void Configure(IApplicationBuilder app, IWebHostEnvironment env) {
        if(env.IsDevelopment()) {
            app.UseDeveloperExceptionPage();
        }
        else {
            app.UseExceptionHandler("/Error");
            // The default HSTS value is 30 days. To change this for production scenarios, see: https://aka.ms/aspnetcore-hsts.
            app.UseHsts();
        }
        app.UseHttpsRedirection();
        app.UseRequestLocalization();
        app.UseStaticFiles();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseAntiforgery();
        app.UseXaf();
        app.UseEndpoints(endpoints => {
            endpoints.MapXafEndpoints();
            endpoints.MapBlazorHub();
            endpoints.MapFallbackToPage("/_Host");
            endpoints.MapControllers();
        });
    }
}
