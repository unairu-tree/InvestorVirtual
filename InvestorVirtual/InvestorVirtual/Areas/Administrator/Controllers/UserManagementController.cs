namespace InvestorVirtual.Web.Areas.Administrator.Controllers;

using Microsoft.AspNetCore.Mvc;

using InvestorVirtual.Services.Core.Contracts;
using InvestorVirtual.Web.Areas.Administrator.ViewModels;
using InvestorVirtual.Services.Core.Data.Administrator.Response;

public class UserManagementController(IAdministratorService administratorService) : BaseAdministratorController
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        string? adminId = GetUserId();

        IEnumerable<UsersWithRolesResponseModel> users = await administratorService.GetUsersWithRolesAsync();
        IEnumerable<string> roles = await administratorService.GetRoleNamesAsync();

        IEnumerable<UsersWithRolesViewModel> usersAndRoles = users.Select(user => new UsersWithRolesViewModel
        {
            CurrentAdminId = adminId!,
            UserId = user.UserId,
            UserEmail = user.UserEmail,
            UserRole = user.UserRole,
            AvailableRoles = roles
        }).ToList();

        return View(usersAndRoles);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignRole(string userId, string roleName)
    {
        string? currentAdminId = GetUserId();
        if (string.IsNullOrEmpty(currentAdminId))
        {
            return Forbid();
        }

        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(roleName))
        {
            return BadRequest();
        }

        bool success = await administratorService.AssignRoleAsync(userId, roleName, currentAdminId);
        TempData[success ? "SuccessMessage" : "ErrorMessage"] = success
            ? "User role updated successfully!"
            : "Unable to update user role!";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(string userId)
    {
        string? currentAdminId = GetUserId();
        if (string.IsNullOrEmpty(currentAdminId))
        {
            return Forbid();
        }

        if (string.IsNullOrEmpty(userId))
        {
            return BadRequest();
        }

        bool success = await administratorService.DeleteUserAsync(userId, currentAdminId);
        TempData[success ? "SuccessMessage" : "ErrorMessage"] = success
            ? "User deleted and session invalidated!"
            : "Unable to delete user!";

        return RedirectToAction(nameof(Index));
    }
}