namespace InvestorVirtual.Controllers.Tests;

using InvestorVirtual.Services.Core.Contracts;
using InvestorVirtual.Services.Core.Data.Administrator.Response;
using InvestorVirtual.Web.Areas.Administrator.Controllers;
using InvestorVirtual.Web.Areas.Administrator.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Moq;

public class StockManagementControllerTests
{
    [Test]
    public async Task Index_MapsAllAssetsIncludingDeletedStatus()
    {
        Mock<IAdministratorService> service = new();
        service.Setup(x => x.GetAllAssets()).ReturnsAsync(new[]
        {
            new AssetsResponseModel { Id = 7, Ticker = "ABC", CompanyName = "Alpha", LogoPath = "a.png", IsDeleted = true }
        });
        StockManagementController controller = new(service.Object);

        ViewResult result = (ViewResult)await controller.Index();
        AssetsViewModel model = ((IEnumerable<AssetsViewModel>)result.Model!).Single();

        Assert.That(model.Id, Is.EqualTo(7));
        Assert.That(model.Ticker, Is.EqualTo("ABC"));
        Assert.That(model.CompanyName, Is.EqualTo("Alpha"));
        Assert.That(model.LogoPath, Is.EqualTo("a.png"));
        Assert.That(model.IsDeleted, Is.True);
    }

    [TestCase(true, "SuccessMessage", "Asset delisted and connected events hidden!")]
    [TestCase(false, "ErrorMessage", "Unable to delist asset!")]
    public async Task Delist_SetsResultMessageAndRedirects(bool success, string key, string message)
    {
        Mock<IAdministratorService> service = new();
        service.Setup(x => x.DelistAssetAsync(9)).ReturnsAsync(success);
        StockManagementController controller = new(service.Object);
        ControllerTestHelpers.SetUser(controller, "admin");

        RedirectToActionResult result = (RedirectToActionResult)await controller.Delist(9);

        Assert.That(result.ActionName, Is.EqualTo("Index"));
        Assert.That(controller.TempData[key], Is.EqualTo(message));
        service.Verify(x => x.DelistAssetAsync(9), Times.Once);
    }

    [TestCase(true, "SuccessMessage", "Asset and connected events recovered!")]
    [TestCase(false, "ErrorMessage", "Unable to recover asset!")]
    public async Task Relist_SetsResultMessageAndRedirects(bool success, string key, string message)
    {
        Mock<IAdministratorService> service = new();
        service.Setup(x => x.ListAssetAsync(4)).ReturnsAsync(success);
        StockManagementController controller = new(service.Object);
        ControllerTestHelpers.SetUser(controller, "admin");

        RedirectToActionResult result = (RedirectToActionResult)await controller.Relist(4);

        Assert.That(result.ActionName, Is.EqualTo("Index"));
        Assert.That(controller.TempData[key], Is.EqualTo(message));
        service.Verify(x => x.ListAssetAsync(4), Times.Once);
    }

    [TestCase(true, "SuccessMessage", "Asset permanently deleted!")]
    [TestCase(false, "ErrorMessage", "Unable to delete asset!")]
    public async Task Delete_SetsResultMessageAndRedirects(bool success, string key, string message)
    {
        Mock<IAdministratorService> service = new();
        service.Setup(x => x.DeleteAssetAsync("ABC")).ReturnsAsync(success);
        StockManagementController controller = new(service.Object);
        ControllerTestHelpers.SetUser(controller, "admin");

        RedirectToActionResult result = (RedirectToActionResult)await controller.Delete("ABC");

        Assert.That(result.ActionName, Is.EqualTo("Index"));
        Assert.That(controller.TempData[key], Is.EqualTo(message));
        service.Verify(x => x.DeleteAssetAsync("ABC"), Times.Once);
    }

    [Test]
    public void MutatingActions_ArePostAndAntiForgeryProtected()
    {
        foreach (string actionName in new[] { "Delist", "Relist", "Delete" })
        {
            var method = typeof(StockManagementController).GetMethod(actionName)!;
            Assert.That(method.GetCustomAttributes(typeof(HttpPostAttribute), true), Is.Not.Empty);
            Assert.That(method.GetCustomAttributes(typeof(ValidateAntiForgeryTokenAttribute), true), Is.Not.Empty);
        }
    }
}