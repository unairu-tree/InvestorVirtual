namespace InvestorVirtual.Web.Infrastructure.Extensions;

using InvestorVirtual.Data.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

public static class WebApplicationExtensions
{
    public static WebApplication RegisterDefaultRoles(this WebApplication webApplication)
    {
        using IServiceScope serviceScope = webApplication.Services.CreateScope();
        IServiceProvider serviceProvider = serviceScope.ServiceProvider;

        RoleConfiguration.ConfigureDefaultRoles(serviceProvider);

        return webApplication;
    }
}