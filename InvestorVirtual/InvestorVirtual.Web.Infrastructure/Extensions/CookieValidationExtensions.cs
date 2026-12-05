namespace InvestorVirtual.Web.Infrastructure.Extensions;

using System.Security.Claims;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Authentication.Cookies;

// This class contains extension methods for cookie validation in the application. It provides functionality to handle user validation, including checking for deleted or reassigned users, and updating the user's claims principal accordingly
public static class CookieValidationExtensions
{
    public static void UseCachedUserValidation(this CookieAuthenticationOptions options)
    {
        Func<CookieValidatePrincipalContext, Task> previousOnValidatePrincipal = options.Events.OnValidatePrincipal;

        options.Events.OnValidatePrincipal = async context =>
        {
            IMemoryCache cache = context.HttpContext.RequestServices.GetRequiredService<IMemoryCache>();
            string? userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!string.IsNullOrEmpty(userId))
            {
                if (await HandleDeletedUserAsync(context, cache, userId))
                {
                    return;
                }

                await HandleReassignedUserAsync(context, cache, userId);
            }

            if (previousOnValidatePrincipal != null)
            {
                await previousOnValidatePrincipal(context);
            }
        };
    }

    // Handles the case where a user has been deleted. If the user is found in the cache as deleted, it rejects the principal and signs out the user
    private static async Task<bool> HandleDeletedUserAsync(CookieValidatePrincipalContext context, IMemoryCache cache, string userId)
    {
        // Searches for target user to see if they are tagged as deleted from the deletion method in the AdministratorService class
        string cacheKey = $"DeletedUser_{userId}";

        // If not found - returns false
        if (!cache.TryGetValue(cacheKey, out _))
        {
            return false;
        }

        cache.Remove(cacheKey); // If found - removes the user from the cache;
        context.RejectPrincipal(); // Rejects the principal;

        await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme); // And signs out the user
        return true;
    }

    // Handles the case where a user has been reassigned. If the user is found in the cache as reassigned, it refreshes the principal and renews the cookie
    private static async Task HandleReassignedUserAsync(CookieValidatePrincipalContext context, IMemoryCache cache, string userId)
    {
        // Searches for target user to see if they are tagged as reassigned from the reassignment method in the AdministratorService class
        string cacheKey = $"ReassignedUser_{userId}";

        // If not found - returns
        if (!cache.TryGetValue(cacheKey, out _))
        {
            return;
        }

        // Gets UserManager for this request to look up the user
        UserManager<IdentityUser> userManager = context.HttpContext.RequestServices
            .GetRequiredService<UserManager<IdentityUser>>();

        // Gets the factory that builds a new user identity with updated roles
        IUserClaimsPrincipalFactory<IdentityUser> claimsFactory = context.HttpContext.RequestServices
            .GetRequiredService<IUserClaimsPrincipalFactory<IdentityUser>>();

        // Finds the user in the database using their ID
        IdentityUser? user = await userManager.FindByIdAsync(userId);

        // If the user exists, creates a new identity with current roles, uses it now, and updates the cookie
        if (user != null)
        {
            ClaimsPrincipal freshPrincipal = await claimsFactory.CreateAsync(user);
            context.ReplacePrincipal(freshPrincipal);
            context.ShouldRenew = true;
        }

        // Deletes the cache entry so this refresh only happens once
        cache.Remove(cacheKey);
    }
}