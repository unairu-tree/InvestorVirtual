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
}