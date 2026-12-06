namespace InvestorVirtual.Controllers.Tests;

using InvestorVirtual.Services.Core.Contracts;
using InvestorVirtual.Services.Core.Data.Investment.Request;
using InvestorVirtual.Services.Core.Data.Investment.Response;
using InvestorVirtual.Web.Controllers.Api;
using InvestorVirtual.Web.ViewModels.Investment;
using Microsoft.AspNetCore.Mvc;
using Moq;

public class TradingApiControllerTests
{
    [TestCase(true)]
    [TestCase(false)]
    public async Task BuyStock_MapsAuthenticatedUserAndReturnsServiceResult(bool success)
    {
        Mock<IInvestmentService> service = new();
        service.Setup(x => x.PortfolioExistsAsync("user")).ReturnsAsync(true);
        service.Setup(x => x.BuyStockAsync(It.IsAny<BuyStockRequestModel>())).ReturnsAsync(new TradeResultResponseModel
        {
            Success = success, Message = success ? "Bought it" : null, ErrorMessage = success ? null : "Trade rejected"
        });
        TradingApiController controller = new(service.Object);
        ControllerTestHelpers.SetUser(controller, "user");

        IActionResult result = await controller.BuyStock(new BuyStockInputModel { Ticker = "ABC", Quantity = 2m });

        if (success)
        {
            OkObjectResult ok = (OkObjectResult)result;
            Assert.That(ControllerTestHelpers.GetProperty<string>(ok.Value!, "message"), Is.EqualTo("Bought it"));
        }
        else
        {
            BadRequestObjectResult bad = (BadRequestObjectResult)result;
            Assert.That(ControllerTestHelpers.GetProperty<string>(bad.Value!, "message"), Is.EqualTo("Trade rejected"));
        }
        service.Verify(x => x.BuyStockAsync(It.Is<BuyStockRequestModel>(r => r.UserId == "user" && r.Ticker == "ABC" && r.Quantity == 2m)), Times.Once);
    }

    [Test]
    public async Task SellStock_MapsInputAndUsesFallbackResponseMessages()
    {
        Mock<IInvestmentService> service = new();
        service.Setup(x => x.PortfolioExistsAsync("user")).ReturnsAsync(true);
        service.Setup(x => x.SellStockAsync(It.IsAny<SellStockRequestModel>())).ReturnsAsync(new TradeResultResponseModel { Success = true });
        TradingApiController controller = new(service.Object);
        ControllerTestHelpers.SetUser(controller, "user");

        OkObjectResult result = (OkObjectResult)await controller.SellStock(new SellStockInputModel { Ticker = "XYZ", Quantity = 1m });

        Assert.That(ControllerTestHelpers.GetProperty<string>(result.Value!, "message"), Is.EqualTo("Sell order executed."));
        service.Verify(x => x.SellStockAsync(It.Is<SellStockRequestModel>(r => r.UserId == "user" && r.Ticker == "XYZ" && r.Quantity == 1m)), Times.Once);
    }

    [Test]
    public async Task TradingActions_RejectUnauthenticatedMissingPortfolioAndZeroQuantity()
    {
        Mock<IInvestmentService> service = new();
        TradingApiController controller = new(service.Object);
        ControllerTestHelpers.SetUser(controller, null);
        UnauthorizedObjectResult unauthorized = (UnauthorizedObjectResult)await controller.BuyStock(new BuyStockInputModel { Ticker = "ABC", Quantity = 1m });
        Assert.That(ControllerTestHelpers.GetProperty<string>(unauthorized.Value!, "message"), Is.EqualTo("You must be logged in."));
        Assert.That(await controller.SellStock(new SellStockInputModel { Ticker = "ABC", Quantity = 1m }), Is.TypeOf<UnauthorizedObjectResult>());
        service.Verify(x => x.PortfolioExistsAsync(It.IsAny<string>()), Times.Never);

        ControllerTestHelpers.SetUser(controller, "user");
        service.Setup(x => x.PortfolioExistsAsync("user")).ReturnsAsync(false);
        BadRequestObjectResult noPortfolio = (BadRequestObjectResult)await controller.BuyStock(new BuyStockInputModel { Ticker = "ABC", Quantity = 1m });
        Assert.That(ControllerTestHelpers.GetProperty<string>(noPortfolio.Value!, "message"), Is.EqualTo("Portfolio does not exist."));
        service.Verify(x => x.BuyStockAsync(It.IsAny<BuyStockRequestModel>()), Times.Never);

        service.Setup(x => x.PortfolioExistsAsync("user")).ReturnsAsync(true);
        BadRequestObjectResult zero = (BadRequestObjectResult)await controller.SellStock(new SellStockInputModel { Ticker = "ABC", Quantity = 0m });
        Assert.That(ControllerTestHelpers.GetProperty<string>(zero.Value!, "Message"), Is.EqualTo("Order quantity cannot be zero."));
        service.Verify(x => x.SellStockAsync(It.IsAny<SellStockRequestModel>()), Times.Never);
    }

    [Test]
    public void Endpoints_HaveAuthorizationPostAndAntiForgeryMetadata()
    {
        Assert.That(typeof(TradingApiController).GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), true), Is.Not.Empty);
        foreach (string methodName in new[] { nameof(TradingApiController.BuyStock), nameof(TradingApiController.SellStock) })
        {
            var method = typeof(TradingApiController).GetMethod(methodName)!;
            Assert.That(method.GetCustomAttributes(typeof(HttpPostAttribute), true), Is.Not.Empty);
            Assert.That(method.GetCustomAttributes(typeof(ValidateAntiForgeryTokenAttribute), true), Is.Not.Empty);
        }
    }
}