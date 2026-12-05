namespace InvestorVirtual.Web;

using System.Security.Claims;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

using InvestorVirtual.Data;
using InvestorVirtual.Services.Core;
using InvestorVirtual.Services.Core.Contracts;
using InvestorVirtual.Web.Infrastructure.Extensions;

public class Program
{
    const string LocalDevAndSameOriginPolicy = "LocalDevAndSameOriginPolicy";

    public static void Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

        // Add services to the container.
        string connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
        builder.Services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString));
        builder.Services.AddDatabaseDeveloperPageExceptionFilter();

        builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
            {
                IdentityConfigurationOptions(options, builder.Configuration);
            })
            .AddRoles<IdentityRole>()
            .AddUserManager<UserManager<IdentityUser>>()
            .AddRoleManager<RoleManager<IdentityRole>>()
            .AddDefaultTokenProviders()
            .AddDefaultUI()
            .AddEntityFrameworkStores<ApplicationDbContext>();

        builder.Services.AddControllersWithViews(options =>
        {
            options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
        });
        builder.Services.AddRazorPages(options =>
        {
            options.Conventions.AuthorizeAreaFolder("Identity", "/Account/Manage");
            options.Conventions.AuthorizeAreaPage("Identity", "/Account/Logout");
        });

        builder.Services.AddCors(options =>
        {
            options.AddPolicy(LocalDevAndSameOriginPolicy, policy =>
            {
                policy.WithOrigins("https://localhost:7043", "http://localhost:5159") // Replace with the actual ports the application uses (if needed)
                      .AllowAnyHeader()
                      .AllowAnyMethod()
                      .AllowCredentials();
            });
        });

        builder.Services.RegisterRepositoriesFromAssembly(typeof(ApplicationDbContext).Assembly);

        builder.Services.AddScoped<IHomeService, HomeService>();
        builder.Services.AddScoped<ILearningService, LearningService>();
        builder.Services.AddScoped<IInvestmentService, InvestmentService>();
        builder.Services.AddScoped<ITermCategoryService, TermCategoryService>();
        builder.Services.AddScoped<IDaySimulationService, DaySimulationService>();
        builder.Services.AddScoped<IAdministratorService, AdministratorService>();

        // This portion of the code is added specifically to support instantanious logouts after a user has been deleted by an administrator
        builder.Services.AddMemoryCache();
        builder.Services.ConfigureApplicationCookie(options =>
        {
            options.UseCachedUserValidation();

            // DEPRECATED: The below code is replaced by the extension method UseCachedUserValidation() which is defined in the CookieValidationExtensions.cs file

                // // Calling the OnValidatePrincipal event to check if the user has been managed and is present in the cache
                // Func<CookieValidatePrincipalContext, Task> previousOnValidatePrincipal = options.Events.OnValidatePrincipal;
                // options.Events.OnValidatePrincipal = async context =>
                // {
                //     IMemoryCache cache = context.HttpContext.RequestServices.GetRequiredService<IMemoryCache>();
                //     string? userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                // 
                //     if (!string.IsNullOrEmpty(userId))
                //     {
                //         // If the user has been deleted and added to the server cache, it rejects the principal and signs out the user
                //         // It should behave like a cookie with 0 duration BUT ONLY FOR THE DELETED USER
                //         if (cache.TryGetValue($"DeletedUser_{userId}", out _))
                //         {
                //             cache.Remove($"DeletedUser_{userId}");
                //             context.RejectPrincipal();
                //             await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                //             return;
                //         }
                // 
                //         // If the user has been reassigned and added to the server cache, it refreshes the principal and renews the cookie
                //         if (cache.TryGetValue($"ReassignedUser_{userId}", out _))
                //         {
                //             UserManager<IdentityUser> userManager = context.HttpContext.RequestServices
                //                 .GetRequiredService<UserManager<IdentityUser>>();
                //             IUserClaimsPrincipalFactory<IdentityUser> claimsFactory = context.HttpContext.RequestServices
                //                 .GetRequiredService<IUserClaimsPrincipalFactory<IdentityUser>>();
                // 
                //             IdentityUser? user = await userManager.FindByIdAsync(userId);
                //             if (user != null)
                //             {
                //                 ClaimsPrincipal freshPrincipal = await claimsFactory.CreateAsync(user);
                //                 context.ReplacePrincipal(freshPrincipal);
                //                 context.ShouldRenew = true;
                //             }
                // 
                //             cache.Remove($"ReassignedUser_{userId}");
                //         }
                //     }
                // 
                //     if (previousOnValidatePrincipal != null)
                //     {
                //         await previousOnValidatePrincipal(context);
                //     }
                // };

            // DEPRECATED: The above code is replaced by the extension method UseCachedUserValidation() which is defined in the CookieValidationExtensions.cs file
        });

        WebApplication app = builder.Build();

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.UseMigrationsEndPoint();
        }
        else
        {
            app.UseExceptionHandler("/Home/Error");
            // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
            app.UseHsts();
        }

        app.UseHttpsRedirection();
        app.UseRouting();

        app.UseCors(LocalDevAndSameOriginPolicy);

        app.UseStatusCodePagesWithReExecute("/Home/Error", "?statusCode={0}");

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapStaticAssets();

        app.MapControllerRoute(
            name: "areas",
            pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
            .WithStaticAssets();
        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}")
            .WithStaticAssets();
        app.MapRazorPages()
           .WithStaticAssets();

        app.RegisterDefaultRoles(builder.Configuration);

        app.Run();
    }

    private static void IdentityConfigurationOptions(IdentityOptions options, IConfiguration configuration)
    {
        options.Password.RequireDigit = configuration
            .GetValue<bool>("Identity:Password:RequireDigit");
        options.Password.RequiredLength = configuration
            .GetValue<int>("Identity:Password:RequiredLength");
        options.Password.RequiredUniqueChars = configuration
            .GetValue<int>("Identity:Password:RequiredUniqueChars");
        options.Password.RequireNonAlphanumeric = configuration
            .GetValue<bool>("Identity:Password:RequireNonAlphanumeric");
        options.Password.RequireUppercase = configuration
            .GetValue<bool>("Identity:Password:RequireUppercase");
        options.Password.RequireLowercase = configuration
            .GetValue<bool>("Identity:Password:RequireLowercase");

        options.SignIn.RequireConfirmedAccount = configuration
            .GetValue<bool>("Identity:SignIn:RequireConfirmedAccount");
        options.SignIn.RequireConfirmedEmail = configuration
            .GetValue<bool>("Identity:SignIn:RequireConfirmedEmail");
        options.SignIn.RequireConfirmedPhoneNumber = configuration
            .GetValue<bool>("Identity:SignIn:RequireConfirmedPhoneNumber");

        options.User.RequireUniqueEmail = configuration
            .GetValue<bool>("Identity:User:RequireUniqueEmail");
    }
}