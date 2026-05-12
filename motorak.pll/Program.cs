using Hangfire;
using Hangfire.Dashboard;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.EntityFrameworkCore;
using motorak.bll.Mapper.CartMapping;
using motorak.bll.Services.Abstractions;
using motorak.bll.Services.Implementations;
using motorak.dal.DataTemp;
using motorak.dal.Entites;
using motorak.dal.Repo.Abstractions;
using motorak.dal.Repo.Implementations;
using motorak.DAL.DataBase;
using motorak.pll.Language;
using Motorak.BLL.Mapper.CarMapping;
using Motorak.BLL.Mapper.CustomerMapping;
using Motorak.BLL.Mapper.MechanicMappin;
using Motorak.BLL.Mapper.ServiceMapping;
using Motorak.BLL.Mapper.ServiceReviewMapping;
using Motorak.BLL.Mapper.TransactionMapping;
using Motorak.BLL.Services;
using Motorak.BLL.Services.Abstractions;
using Motorak.BLL.Services.Implementations;
using Motorak.DAl.Repo.Abstractions;
using Motorak.DAl.Repo.Implementations;
using Motorak.DAL.Repo.Abstractions;
using Motorak.DAL.Repo.Implementations;
using Motorak.Utility;
using System.Globalization;

namespace motorak.pll
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // ==========================================================
            // 1. DATABASE CONTEXT
            // ==========================================================
            var connectionString = builder.Configuration.GetConnectionString("defaultConnection");
            builder.Services.AddDbContext<MotorakDbContext>(options =>
                options.UseSqlServer(connectionString));

            // ==========================================================
            // 2. IDENTITY (User & Roles)
            // ==========================================================
            builder.Services.AddIdentity<User, IdentityRole>(options =>
            {
                options.SignIn.RequireConfirmedAccount = false;
                options.SignIn.RequireConfirmedEmail = false;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequireUppercase = true;
                options.Password.RequiredLength = 8;
                options.Password.RequiredUniqueChars = 1;
                options.User.RequireUniqueEmail = true;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(30);
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddEntityFrameworkStores<MotorakDbContext>()
            .AddDefaultTokenProviders()
            .AddDefaultUI();

            // ==========================================================
            // 3. SESSION & HTTP CONTEXT
            // ==========================================================
            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromHours(2);
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            });
            builder.Services.AddHttpContextAccessor(); // only once

            // ==========================================================
            // 4. COOKIE AUTHENTICATION SETTINGS
            // ==========================================================
            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Identity/Account/Login";
                options.LogoutPath = "/Identity/Account/Logout";
                options.AccessDeniedPath = "/Identity/Account/AccessDenied";
                options.ExpireTimeSpan = TimeSpan.FromHours(12);
                options.SlidingExpiration = true;
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            });

            builder.Services.AddRazorPages();

            // ==========================================================
            // 5. EMAIL SENDER (for Identity)
            // ==========================================================
            builder.Services.AddTransient<IEmailSender, DummyEmailSender>();

            // ==========================================================
            // 6. MVC + LOCALIZATION
            // ==========================================================
            builder.Services.AddControllersWithViews()
                .AddViewLocalization(LanguageViewLocationExpanderFormat.Suffix)
                .AddDataAnnotationsLocalization(options =>
                {
                    options.DataAnnotationLocalizerProvider = (type, factory) =>
                        factory.Create(typeof(SharedResource));
                });

            // ==========================================================
            // 7. REPOSITORIES (DAL)
            // ==========================================================
            builder.Services.AddScoped<ICarRebo, CarRebo>();
            builder.Services.AddScoped<ICustomerRebo, CustomerRebo>();
            builder.Services.AddScoped<IMechanicRebo, MechanicRebo>();
            builder.Services.AddScoped<ITransactionRepo, TransactionRepo>();
            builder.Services.AddScoped<IPurchaseRepo, PurchaseRepo>();
            builder.Services.AddScoped<IRentRepo, RentRepo>();
            builder.Services.AddScoped<IServiceReviewRepo, ServiceReviewRepo>();
            builder.Services.AddScoped<IServiceRepo, ServiceRepo>();
            builder.Services.AddScoped<ICartRepo, CartRepo>();

            // ==========================================================
            // 8. SERVICES (BLL)
            // ==========================================================
            builder.Services.AddScoped<ICarServicecs, CarService>();
            builder.Services.AddScoped<ICustomerService, CustomerService>();
            builder.Services.AddScoped<IMechanicService, MechanicService>();
            builder.Services.AddScoped<ITransactionService, TransactionService>();
            builder.Services.AddScoped<IPurchaseService, PurchaseService>();
            builder.Services.AddScoped<IRentService, RentService>();
            builder.Services.AddScoped<IServiceReviewService, ServiceReviewService>();
            builder.Services.AddScoped<IServiceServicecs, ServiceServices>();
            builder.Services.AddScoped<ICartService, CartService>();
            builder.Services.AddScoped<IReminderService, ReminderService>();

            // ==========================================================
            // 9. HANGFIRE (Background jobs)
            // ==========================================================
            builder.Services.AddHangfire(x => x.UseSqlServerStorage(connectionString));
            builder.Services.AddHangfireServer();

            // ==========================================================
            // 10. AUTOMAPPER
            // ==========================================================
            builder.Services.AddAutoMapper(cfg =>
            {
                cfg.AddProfile(new CarProfile());
                cfg.AddProfile(new CustomerProfile());
                cfg.AddProfile(new MechanicProfile());
                cfg.AddProfile(new ServiceProfile());
                cfg.AddProfile(new ServiceReviewProfile());
                cfg.AddProfile(new TransactionsProfile());
                cfg.AddProfile(new CartProfile());
            });

            // ==========================================================
            // 11. EXTERNAL LOGIN (Google & Facebook) - SECURE FROM appsettings.json
            // ==========================================================
            var authenticationBuilder = builder.Services.AddAuthentication();

            // Google OAuth
            var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
            var googleSecret = builder.Configuration["Authentication:Google:ClientSecret"];
            if (!string.IsNullOrEmpty(googleClientId) && !string.IsNullOrEmpty(googleSecret))
            {
                authenticationBuilder.AddGoogle(options =>
                {
                    options.ClientId = googleClientId;
                    options.ClientSecret = googleSecret;
                });
            }

            // Facebook OAuth
            var fbAppId = builder.Configuration["Authentication:Facebook:AppId"];
            var fbSecret = builder.Configuration["Authentication:Facebook:AppSecret"];
            if (!string.IsNullOrEmpty(fbAppId) && !string.IsNullOrEmpty(fbSecret))
            {
                authenticationBuilder.AddFacebook(options =>
                {
                    options.AppId = fbAppId;
                    options.AppSecret = fbSecret;
                });
            }

            var app = builder.Build();

            // ==========================================================
            // 12. DATABASE SEEDING (Roles + initial data)
            // ==========================================================
            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                try
                {
                    var context = services.GetRequiredService<MotorakDbContext>();
                    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
                    var userManager = services.GetRequiredService<UserManager<User>>();

                    await context.Database.EnsureCreatedAsync();
                    await SeedRoles(roleManager);
                    await DbSeeder.SeedAsync(context);
                }
                catch (Exception ex)
                {
                    var logger = services.GetRequiredService<ILogger<Program>>();
                    logger.LogError(ex, "An error occurred while seeding the database.");
                }
            }

            // ==========================================================
            // 13. MIDDLEWARE PIPELINE
            // ==========================================================
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseRouting();
            app.UseAuthentication(); // Must come before Authorization
            app.UseAuthorization();
            app.UseSession();

            app.MapRazorPages();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            // Localization (Arabic/English)
            var supportedCultures = new[] {
                new CultureInfo("ar-EG"),
                new CultureInfo("en-US"),
            };
            app.UseRequestLocalization(new RequestLocalizationOptions
            {
                DefaultRequestCulture = new RequestCulture("en-US"),
                SupportedCultures = supportedCultures,
                SupportedUICultures = supportedCultures,
                RequestCultureProviders = new List<IRequestCultureProvider>
                {
                    new QueryStringRequestCultureProvider(),
                    new CookieRequestCultureProvider()
                }
            });

            // ==========================================================
            // 14. HANGFIRE DASHBOARD - SECURED (Admin only)
            // ==========================================================
            app.UseHangfireDashboard("/Mustafa", new DashboardOptions
            {
                Authorization = new[] { new HangfireAuthorizationFilter() }
            });

            RecurringJob.AddOrUpdate<ReminderService>(x => x.ShowReminder(), Cron.Minutely);
            app.Run();
        }

        // Helper to seed default roles
        private static async Task SeedRoles(RoleManager<IdentityRole> roleManager)
        {
            string[] roles = { Seed.Role_Admin, Seed.Role_Customer, Seed.Role_Mechanic };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    // ==========================================================
    // Custom Hangfire Authorization Filter - only Admins can access dashboard
    // ==========================================================
    public class HangfireAuthorizationFilter : IDashboardAuthorizationFilter
    {
        public bool Authorize(DashboardContext context)
        {
            var httpContext = context.GetHttpContext();
            return httpContext.User.Identity?.IsAuthenticated == true &&
                   httpContext.User.IsInRole(Seed.Role_Admin);
        }
    }
}