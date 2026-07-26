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
using DevexpressXAFBlazorOtp.Authenticator;
using Orene.Xaf.Otp;
using Orene.Xaf.Otp.EmailSms;

namespace DevexpressXAFBlazorOtp.Blazor.Server;

public class Startup {
    public Startup(IConfiguration configuration) {
        Configuration = configuration;
    }

    public IConfiguration Configuration { get; }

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
                    options.UseOtp(otp => {
                        // Host User Interface mode (no tenant resolved, e.g. the 'Admin' super
                        // administrator). The host database is served by XAF's built-in service
                        // DbContext, which only knows Tenant / ModelDifference / ModuleInfo /
                        // PermissionPolicyRole / ApplicationUser / ApplicationUserLoginInfo:
                        // "Modules that register their own persistent types do not work in Host
                        // User Interface mode" (https://docs.devexpress.com/eXpressAppFramework/404436/multitenancy).
                        // TwoFactorAuth and UserTotpCredential are tenant-only types, so there
                        // is no second factor to enforce here.
                        otp.SkipChallenge = (serviceProvider, _) =>
                            serviceProvider.GetService<ITenantProvider>()?.TenantId == null;
                    });
                });
        });

        // Which factors this application offers. Core dispatches on the name returned by
        // ApplicationUser's IOtpUser implementation; adding a factor is a registration here,
        // not a change to any of the OTP packages.
        services.AddOtpDeliveredCodeFactor(OtpFactorNames.Email);
        services.AddOtpDeliveredCodeFactor(OtpFactorNames.Sms);
        services.AddSingleton<IOtpFactorProvider, AuthenticatorOtpFactorProvider>();

        // Demo delivery: logs the code instead of sending it, and always issues 13579 so the
        // sample stays reproducible. Replace both registrations in a real deployment.
        services.AddSingleton<IOtpCodeSender, DemoOtpCodeSender>();
        services.AddSingleton<IOtpCodeGenerator, DemoOtpCodeGenerator>();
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
