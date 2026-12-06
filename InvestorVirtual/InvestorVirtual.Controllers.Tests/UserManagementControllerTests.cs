namespace InvestorVirtual.Controllers.Tests;

using InvestorVirtual.Services.Core.Contracts;
using InvestorVirtual.Services.Core.Data.Administrator.Response;
using InvestorVirtual.Web.Areas.Administrator.Controllers;
using InvestorVirtual.Web.Areas.Administrator.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Moq;

public class UserManagementControllerTests
{
    [Test]
    public async Task Index_MapsUsersRolesAndCurrentAdministrator()
    {
        Mock<IAdministratorService> service = new();
        service.Setup(x => x.GetUsersWithRolesAsync()).ReturnsAsync(new[]
        {
            new UsersWithRolesResponseModel { UserId = "u1", UserEmail = "user@example.com", UserRole = "User" }
        });
        service.Setup(x => x.GetRoleNamesAsync()).ReturnsAsync(new[] { "Administrator", "User" });
        UserManagementController controller = new(service.Object);
        ControllerTestHelpers.SetUser(controller, "admin");

        ViewResult result = (ViewResult)await controller.Index();
        UsersWithRolesViewModel model = ((IEnumerable<UsersWithRolesViewModel>)result.Model!).Single();

        Assert.That(model.CurrentAdminId, Is.EqualTo("admin"));
        Assert.That(model.UserId, Is.EqualTo("u1"));
        Assert.That(model.UserEmail, Is.EqualTo("user@example.com"));
        Assert.That(model.UserRole, Is.EqualTo("User"));
        Assert.That(model.AvailableRoles, Is.EqualTo(new[] { "Administrator", "User" }));
    }

    [TestCase(null)]
    [TestCase("")]
    public async Task AssignRole_WithoutAdministratorIdReturnsForbid(string? adminId)
    {
        Mock<IAdministratorService> service = new();
        UserManagementController controller = new(service.Object);
        ControllerTestHelpers.SetUser(controller, adminId);

        Assert.That(await controller.AssignRole("user", "Moderator"), Is.TypeOf<ForbidResult>());
        service.Verify(x => x.AssignRoleAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [TestCase(null, "User")]
    [TestCase("u1", "")]
    public async Task AssignRole_WithMissingInputReturnsBadRequest(string? userId, string role)
    {
        Mock<IAdministratorService> service = new();
        UserManagementController controller = new(service.Object);
        ControllerTestHelpers.SetUser(controller, "admin");

        Assert.That(await controller.AssignRole(userId!, role), Is.TypeOf<BadRequestResult>());
        service.Verify(x => x.AssignRoleAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [TestCase(true, "SuccessMessage", "User role updated successfully!")]
    [TestCase(false, "ErrorMessage", "Unable to update user role!")]
    public async Task AssignRole_ReportsServiceResult(bool success, string key, string message)
    {
        Mock<IAdministratorService> service = new();
        service.Setup(x => x.AssignRoleAsync("u1", "Moderator", "admin")).ReturnsAsync(success);
        UserManagementController controller = new(service.Object);
        ControllerTestHelpers.SetUser(controller, "admin");

        RedirectToActionResult result = (RedirectToActionResult)await controller.AssignRole("u1", "Moderator");

        Assert.That(result.ActionName, Is.EqualTo("Index"));
        Assert.That(controller.TempData[key], Is.EqualTo(message));
        service.Verify(x => x.AssignRoleAsync("u1", "Moderator", "admin"), Times.Once);
    }

    [TestCase(true, "SuccessMessage", "User deleted and session invalidated!")]
    [TestCase(false, "ErrorMessage", "Unable to delete user!")]
    public async Task DeleteUser_ReportsServiceResult(bool success, string key, string message)
    {
        Mock<IAdministratorService> service = new();
        service.Setup(x => x.DeleteUserAsync("u1", "admin")).ReturnsAsync(success);
        UserManagementController controller = new(service.Object);
        ControllerTestHelpers.SetUser(controller, "admin");

        RedirectToActionResult result = (RedirectToActionResult)await controller.DeleteUser("u1");

        Assert.That(result.ActionName, Is.EqualTo("Index"));
        Assert.That(controller.TempData[key], Is.EqualTo(message));
        service.Verify(x => x.DeleteUserAsync("u1", "admin"), Times.Once);
    }

    [Test]
    public async Task DeleteUser_WithoutAdministratorOrTargetReturnsForbidOrBadRequest()
    {
        Mock<IAdministratorService> service = new();
        UserManagementController controller = new(service.Object);
        ControllerTestHelpers.SetUser(controller, null);
        Assert.That(await controller.DeleteUser("u1"), Is.TypeOf<ForbidResult>());
        ControllerTestHelpers.SetUser(controller, "admin");
        Assert.That(await controller.DeleteUser(""), Is.TypeOf<BadRequestResult>());
        service.Verify(x => x.DeleteUserAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }
}