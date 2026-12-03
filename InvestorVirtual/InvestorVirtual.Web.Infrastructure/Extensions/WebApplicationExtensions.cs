namespace InvestorVirtual.Web.Infrastructure.Extensions;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using InvestorVirtual.Data.Configuration;

public static class WebApplicationExtensions
{
    public static WebApplication RegisterDefaultRoles(this WebApplication webApplication, ConfigurationManager configuration)
    {
        using IServiceScope serviceScope = webApplication.Services.CreateScope();
        IServiceProvider serviceProvider = serviceScope.ServiceProvider;

        string adminEmail = configuration.GetValue<string>("UserSeed:AdminAccount:Email")
            ?? throw new InvalidOperationException("Admin email not found in configuration.");

        string adminPassword = configuration.GetValue<string>("UserSeed:AdminAccount:Password")
            ?? throw new InvalidOperationException("Admin password not found in configuration.");

        RoleConfiguration.ConfigureDefaultRoles(serviceProvider);
        UserConfiguration.ConfigureAdmin(serviceProvider, adminEmail, adminPassword);

        return webApplication;
    }
}