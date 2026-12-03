namespace InvestorVirtual.Data.Configuration;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

public static class UserConfiguration
{
    public static void ConfigureAdmin(IServiceProvider serviceProvider, string email, string password)
    {
        UserManager<IdentityUser> userManager = serviceProvider.GetRequiredService<UserManager<IdentityUser>>();

        IdentityUser? admin = userManager.FindByNameAsync(email).GetAwaiter().GetResult();

        if (admin != null)
        {
            return;
        }

        admin = new IdentityUser(email)
        {
            Email = email
        };

        IdentityResult result = userManager.CreateAsync(admin, password).GetAwaiter().GetResult();

        if (!result.Succeeded)
        {
            throw new InvalidOperationException("Admin user creation failed.");
        }

        result = userManager.AddToRoleAsync(admin, "Admin").GetAwaiter().GetResult();

        if (!result.Succeeded)
        {
            throw new InvalidOperationException("Admin user role assignment failed.");
        }
    }
}