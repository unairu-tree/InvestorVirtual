namespace InvestorVirtual.Controllers.Tests;

using System.Diagnostics;
using InvestorVirtual.Services.Core.Contracts;
using InvestorVirtual.Services.Core.Data.Investment.Response;
using InvestorVirtual.Web.Controllers;
using InvestorVirtual.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Moq;

public class HomeControllerTests
{
    [Test]
    public async Task Index_ReturnsShowcaseCollection()
    {
        AssetShowcaseModel[] showcases = [new() { Ticker = "ABC", LogoPath = "abc.png" }];
        Mock<IHomeService> service = new();
        service.Setup(x => x.GetAssetShowcasesAsync()).ReturnsAsync(showcases);
        HomeController controller = new(service.Object);

        ViewResult result = (ViewResult)await controller.Index();

        Assert.That(result.Model, Is.SameAs(showcases));
        service.Verify(x => x.GetAssetShowcasesAsync(), Times.Once);
    }

    [Test]
    public void StaticPages_ReturnDefaultViews()
    {
        HomeController controller = new(Mock.Of<IHomeService>());

        Assert.That(((ViewResult)controller.About()).ViewName, Is.Null);
        Assert.That(((ViewResult)controller.Journey()).ViewName, Is.Null);
        Assert.That(((ViewResult)controller.Privacy()).ViewName, Is.Null);
    }

    [TestCase(400, "BadRequest", "Bad request", "The request could not be processed. Check the information you submitted and try again.")]
    [TestCase(401, "Unauthorized", "Sign-in required", "This market terminal requires an authenticated session. Sign in to continue.")]
    [TestCase(403, "Forbidden", "Access restricted", "Your account does not have permission to access this part of the terminal.")]
    [TestCase(404, "NotFound", "Page not found", "The page or market resource you requested could not be found.")]
    [TestCase(500, "ServerError", "Market interruption", "An unexpected server issue interrupted this request. Please try again later.")]
    [TestCase(418, "Error", "Request unavailable", "The request could not be completed. Return to the dashboard or try again later.")]
    public void Error_MapsStatusToViewModelAndResponse(int status, string viewName, string title, string message)
    {
        HomeController controller = new(Mock.Of<IHomeService>());
        ControllerTestHelpers.SetUser(controller, null);
        controller.HttpContext.TraceIdentifier = "trace-123";

        ViewResult result = (ViewResult)controller.Error(status);
        ErrorViewModel model = (ErrorViewModel)result.Model!;

        Assert.That(result.ViewName, Is.EqualTo(viewName));
        Assert.That(model.StatusCode, Is.EqualTo(status));
        Assert.That(model.Title, Is.EqualTo(title));
        Assert.That(model.Message, Is.EqualTo(message));
        Assert.That(model.RequestId, Is.EqualTo("trace-123"));
        Assert.That(controller.Response.StatusCode, Is.EqualTo(status));
    }

    [Test]
    public void Error_DefaultsTo500AndDisablesCaching()
    {
        HomeController controller = new(Mock.Of<IHomeService>());
        ControllerTestHelpers.SetUser(controller, null);

        ViewResult result = (ViewResult)controller.Error(null);
        ErrorViewModel model = (ErrorViewModel)result.Model!;
        ResponseCacheAttribute cache = (ResponseCacheAttribute)typeof(HomeController).GetMethod(nameof(HomeController.Error))!
            .GetCustomAttributes(typeof(ResponseCacheAttribute), true).Single();

        Assert.That(result.ViewName, Is.EqualTo("ServerError"));
        Assert.That(model.StatusCode, Is.EqualTo(500));
        Assert.That(controller.Response.StatusCode, Is.EqualTo(500));
        Assert.That(cache.Duration, Is.EqualTo(0));
        Assert.That(cache.NoStore, Is.True);
        Assert.That(cache.Location, Is.EqualTo(ResponseCacheLocation.None));
    }

    [Test]
    public void Controller_AllowsAnonymousAccess()
    {
        Assert.That(typeof(HomeController).GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AllowAnonymousAttribute), true), Is.Not.Empty);
    }
}