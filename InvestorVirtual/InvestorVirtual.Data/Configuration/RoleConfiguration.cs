namespace InvestorVirtual.Data.Configuration;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

public static class RoleConfiguration
{
    public static string[] DefaultRoles =
    [
        "Administrator",
        "Moderator",
        "User"
    ];

    public static void ConfigureDefaultRoles(IServiceProvider serviceProvider)
    {
        RoleManager<IdentityRole> roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        foreach (string role in DefaultRoles)
        {
            if (!roleManager.RoleExistsAsync(role).GetAwaiter().GetResult())
            {
                roleManager.CreateAsync(new IdentityRole(role)).Wait();
            }
        }
    }
}