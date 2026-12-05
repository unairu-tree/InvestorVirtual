namespace InvestorVirtual.Services.Core.Contracts;

using InvestorVirtual.Services.Core.Data.Administrator.Response;

// This is the interface inherited by the services responsible for the administrator area of the application. It is used to define the methods that will be implemented in the service class
public interface IAdministratorService
{
    // A method to fetch and collect analytics across multiple tables in the database
    AnalyticsResponseModel GetAnalyticsAsync();

    // A method to fetch all users and their roles from the database
    Task<IEnumerable<UsersWithRolesResponseModel>> GetUsersWithRolesAsync();

    // A method to fetch all role names from the database
    Task<IEnumerable<string>> GetRoleNamesAsync();

    // A method to assign a role to a user in the database
    Task<bool> AssignRoleAsync(string userId, string roleName, string? currentAdminId);

    // A method for deleting a user from the database
    Task<bool> DeleteUserAsync(string userId, string? currentAdminId);

    // A method to fetch surface level information about all assets from the database
    Task<IEnumerable<AssetsResponseModel>> GetAllAssets();

    // A method to delist the targeted asset from the site (it remains in the database -> soft-deletion)
    Task<bool> DelistAssetAsync(int id);

    // A method to list the targeted asset back on the site (it uses the recovery option of the repository)
    Task<bool> ListAssetAsync(int id);

    // A method to fully delete the targeted asset from the database
    Task<bool> DeleteAssetAsync(string ticker);
}