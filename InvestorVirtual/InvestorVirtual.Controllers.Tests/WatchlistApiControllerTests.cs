namespace InvestorVirtual.Controllers.Tests;

using InvestorVirtual.Services.Core.Contracts;
using InvestorVirtual.Web.Controllers.Api;
using Microsoft.AspNetCore.Mvc;
using Moq;

public class WatchlistApiControllerTests
{
    [TestCase(true, "ABC added to your Watchlist!")]
    [TestCase(false, "ABC removed from your Watchlist.")]
    public async Task ToggleWatchlist_NormalizesTickerAndReportsToggle(bool added, string expectedMessage)
    {
        Mock<IInvestmentService> service = new();
        service.Setup(x => x.GetOrCreatePortfolioGuidAsync("user")).ReturnsAsync("portfolio");
        service.Setup(x => x.ToggleWatchlistAsync("portfolio", "ABC")).ReturnsAsync(added);
        WatchlistApiController controller = new(service.Object);
        ControllerTestHelpers.SetUser(controller, "user");

        OkObjectResult result = (OkObjectResult)await controller.ToggleWatchlist(" abc ");

        Assert.That(ControllerTestHelpers.GetProperty<string>(result.Value!, "ticker"), Is.EqualTo("ABC"));
        Assert.That(ControllerTestHelpers.GetProperty<bool>(result.Value!, "isBookmarked"), Is.EqualTo(added));
        Assert.That(ControllerTestHelpers.GetProperty<string>(result.Value!, "message"), Is.EqualTo(expectedMessage));
        service.Verify(x => x.GetOrCreatePortfolioGuidAsync("user"), Times.Once);
        service.Verify(x => x.ToggleWatchlistAsync("portfolio", "ABC"), Times.Once);
    }

    [Test]
    public async Task ToggleWatchlist_RejectsMissingUserAndTickerWithoutServiceCalls()
    {
        Mock<IInvestmentService> service = new();
        WatchlistApiController controller = new(service.Object);
        ControllerTestHelpers.SetUser(controller, null);
        UnauthorizedObjectResult unauthorized = (UnauthorizedObjectResult)await controller.ToggleWatchlist("ABC");
        Assert.That(ControllerTestHelpers.GetProperty<string>(unauthorized.Value!, "message"), Is.EqualTo("You must be logged in."));
        ControllerTestHelpers.SetUser(controller, "user");
        BadRequestObjectResult bad = (BadRequestObjectResult)await controller.ToggleWatchlist("");
        Assert.That(ControllerTestHelpers.GetProperty<string>(bad.Value!, "message"), Is.EqualTo("Invalid ticker symbol."));
        service.Verify(x => x.GetOrCreatePortfolioGuidAsync(It.IsAny<string>()), Times.Never);
        service.Verify(x => x.ToggleWatchlistAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public void Endpoint_RequiresAuthorizationAndPost()
    {
        Assert.That(typeof(WatchlistApiController).GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), true), Is.Not.Empty);
        Assert.That(typeof(WatchlistApiController).GetMethod(nameof(WatchlistApiController.ToggleWatchlist))!
            .GetCustomAttributes(typeof(HttpPostAttribute), true), Is.Not.Empty);
    }
}