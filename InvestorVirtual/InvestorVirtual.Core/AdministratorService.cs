namespace InvestorVirtual.Services.Core;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

using InvestorVirtual.Data.Models;
using InvestorVirtual.Data.Repository.Contracts;
using InvestorVirtual.Services.Core.Contracts;
using InvestorVirtual.Services.Core.Data.Administrator.Response;

// This service handles the administrator area of the application. It is responsible for passing data to the controller and implementing the methods defined in the IAdministratorService interface
public class AdministratorService(
    UserManager<IdentityUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IStockRepository stockRepository,
    IEventRepository eventRepository,
    IPortfolioStockRepository portfolioStockRepository,
    ITransactionRepository transactionRepository,
    ILearningRepository learningRepository,
    IMemoryCache memoryCache
    ) : IAdministratorService
{
    // Fetches the counts of various entities in the database for display in the administrator area of the application
    public AnalyticsResponseModel GetAnalyticsAsync()
    {
        int totalUsers = userManager.Users.Count();
        int totalAssets = stockRepository
            .AllAsNoTracking()
            .Count();
        int totalInvestments = portfolioStockRepository
            .AllAsNoTracking()
            .Count();
        int totalTransactions = transactionRepository
            .AllAsNoTracking()
            .Count();
        int totalLearningResources = learningRepository
            .AllAsNoTracking()
            .Count();

        return new AnalyticsResponseModel
        {
            TotalUsers = totalUsers,
            TotalAssets = totalAssets,
            TotalInvestments = totalInvestments,
            TotalTransactions = totalTransactions,
            TotalLearningTerms = totalLearningResources
        };
    }

    // Fetches all users and their roles for display in the administrator area of the application
    public async Task<IEnumerable<UsersWithRolesResponseModel>> GetUsersWithRolesAsync()
    {
        List<IdentityUser> users = await userManager.Users.ToListAsync();
        List<UsersWithRolesResponseModel> usersWithRoles = new();

        foreach (IdentityUser user in users)
        {
            IList<string> roles = await userManager.GetRolesAsync(user);
            string userRole = roles.FirstOrDefault() ?? "No Role";

            usersWithRoles.Add(new UsersWithRolesResponseModel
            {
                UserId = user.Id,
                UserEmail = user.Email!,
                UserRole = userRole
            });
        }

        return usersWithRoles
            .OrderBy(u => GetRolePriority(u.UserRole))
            .ThenBy(u => u.UserEmail)
            .ToList();
    }

    // Fetches all role names for usage in role displays and role assignment in the administrator area of the application
    public async Task<IEnumerable<string>> GetRoleNamesAsync()
    {
        return await roleManager.Roles
            .AsNoTracking()
            .Where(r => r.Name != null)
            .OrderBy(r => r.Name)
            .Select(r => r.Name!)
            .ToListAsync();
    }

    // Changes the current role of the user to the new role specified
    // Built in prevention of self-demotion
    public async Task<bool> AssignRoleAsync(string userId, string roleName, string? currentAdminId)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(roleName))
        {
            return false;
        }

        if (!string.IsNullOrEmpty(currentAdminId) &&
            string.Equals(userId, currentAdminId, StringComparison.Ordinal))
        {
            return false;
        }

        IdentityUser? user = await userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return false;
        }

        bool roleExists = await roleManager.RoleExistsAsync(roleName);
        if (!roleExists)
        {
            return false;
        }

        IList<string> currentRoles = await userManager.GetRolesAsync(user);
        if (currentRoles.Count > 0)
        {
            IdentityResult removeResult = await userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!removeResult.Succeeded)
            {
                return false;
            }
        }

        IdentityResult addResult = await userManager.AddToRoleAsync(user, roleName);

        // If the user has been reassigned, it is added to the cache with the same duration of 30 minutes
        memoryCache.Set($"ReassignedUser_{userId}", true, TimeSpan.FromMinutes(30));
        return addResult.Succeeded;
    }

    // Deletes the user from the database and adds the user to the server cache for 30 minutes to ensure that the user is logged out immediately after deletion
    // Built in prevention of self-deletion
    public async Task<bool> DeleteUserAsync(string userId, string? currentAdminId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        if (!string.IsNullOrEmpty(currentAdminId) &&
            string.Equals(userId, currentAdminId, StringComparison.Ordinal))
        {
            return false;
        }

        IdentityUser? user = await userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return false;
        }

        IdentityResult result = await userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            return false;
        }

        // If the user has been deleted, it is added to the cache with the same duration of 30 minutes
        memoryCache.Set($"DeletedUser_{userId}", true, TimeSpan.FromMinutes(30));
        return true;
    }

    // Fetches all assets from the database for display in the administrator area of the application (including soft-deleted ones)
    public async Task<IEnumerable<AssetsResponseModel>> GetAllAssets()
    {
        return await stockRepository
            .AllWithDeletedAsNoTracking()
            .Select(s => new AssetsResponseModel
            {
                Id = s.Id,
                Ticker = s.Ticker,
                CompanyName = s.CompanyName,
                LogoPath = s.LogoPath,
                IsDeleted = s.IsDeleted
            })
            .ToListAsync();
    }

    // Delists the asset from the site and hides all connected events, but keeps the asset in the database (soft-deletion)
    public async Task<bool> DelistAssetAsync(int id)
    {
        Stock? stock = await stockRepository
            .All()
            .FirstOrDefaultAsync(s => s.Id == id);

        if (stock == null)
        {
            return false;
        }

        IEnumerable<Event> connectedEvents = await eventRepository
            .All()
            .Where(e => e.StockId == id)
            .ToListAsync();

        foreach (Event connectedEvent in connectedEvents)
        {
            eventRepository.SoftDelete(connectedEvent);
        }

        stockRepository.SoftDelete(stock);
        await stockRepository.SaveChangesAsync();
        return true;
    }

    // Lists the asset back on the site and recovers all connected events (recovery)
    public async Task<bool> ListAssetAsync(int id)
    {
        Stock? stock = await stockRepository
            .AllWithDeleted()
            .FirstOrDefaultAsync(s => s.Id == id);

        if (stock == null)
        {
            return false;
        }

        IEnumerable<Event> connectedEvents = await eventRepository
            .AllWithDeleted()
            .Where(e => e.StockId == id)
            .ToListAsync();

        foreach (Event connectedEvent in connectedEvents)
        {
            eventRepository.Recover(connectedEvent);
        }

        stockRepository.Recover(stock);
        await stockRepository.SaveChangesAsync();
        return true;
    }

    // Permanently deletes the asset from the database and all connected events, making it unrecoverable
    public async Task<bool> DeleteAssetAsync(string ticker)
    {
        Stock? stock = await stockRepository
            .AllWithDeleted()
            .FirstOrDefaultAsync(s => s.Ticker == ticker);

        if (stock == null)
        {
            return false;
        }

        stockRepository.Remove(stock);
        await stockRepository.SaveChangesAsync();
        return true;
    }

    // A helper method to determine the priority of roles for sorting purposes. Administrator has the highest priority, followed by Manager, User, and any other roles.
    private static int GetRolePriority(string roleName) => roleName switch
    {
        "Administrator" => 0,
        "Moderator" => 1,
        "User" => 2,
        _ => 99
    };
}