namespace InvestorVirtual.Controllers.Tests;

using InvestorVirtual.Services.Core.Contracts;
using InvestorVirtual.Services.Core.Data.Investment.Response;
using InvestorVirtual.Web.Controllers;
using InvestorVirtual.Web.ViewModels.Investment;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

public class InvestmentControllerTest
{
    private static AssetsResponseModel Asset(int id, string ticker, string company) => new()
    {
        Id = id, Ticker = ticker, CompanyName = company, Sector = "Technology",
        LogoPath = $"{ticker}.png", ShortDescription = $"{company} description"
    };

    [Test]
    public async Task Index_RequiresUserAndProjectsSortedAssets()
    {
        Mock<IInvestmentService> service = new();
        List<AssetsResponseModel> assets = [Asset(2, "BBB", "Beta"), Asset(1, "AAA", "Alpha")];
        service.Setup(x => x.GetAllAssets("search", "sector")).Returns(assets.BuildMockQuery());
        service.Setup(x => x.GetSimulationStatusAsync("user")).ReturnsAsync(2);
        service.Setup(x => x.GetAssetsPerformanceAsync(2, It.IsAny<IEnumerable<int>>()))
            .ReturnsAsync(new Dictionary<int, decimal> { [1] = 4.5m, [2] = -2m });
        InvestmentController controller = new(service.Object, NullLogger<InvestmentController>.Instance);
        ControllerTestHelpers.SetUser(controller, null);
        Assert.That(await controller.Index("search", "sector", null), Is.TypeOf<UnauthorizedResult>());
        service.Verify(x => x.GetAllAssets(It.IsAny<string>(), It.IsAny<string>()), Times.Never);

        ControllerTestHelpers.SetUser(controller, "user");
        ViewResult result = (ViewResult)await controller.Index("search", "sector", null);
        AssetsViewModel[] models = ((IEnumerable<AssetsViewModel>)result.Model!).ToArray();

        Assert.That(models.Select(x => x.Ticker), Is.EqualTo(new[] { "AAA", "BBB" }));
        Assert.That(models[0].CompanyName, Is.EqualTo("Alpha"));
        Assert.That(models[0].Sector, Is.EqualTo("Technology"));
        Assert.That(models[0].PerformancePercent, Is.EqualTo(4.5m));
        Assert.That(models[1].PerformancePercent, Is.EqualTo(-2m));
        service.Verify(x => x.GetAllAssets("search", "sector"), Times.Once);
        service.Verify(x => x.GetAssetsPerformanceAsync(2, It.Is<IEnumerable<int>>(ids => ids.OrderBy(id => id).SequenceEqual(new[] { 1, 2 }))), Times.Once);
    }

    [TestCase("AddedDesc", new[] { "BBB", "AAA" })]
    [TestCase("AlphabeticalAsc", new[] { "AAA", "BBB" })]
    [TestCase("AlphabeticalDesc", new[] { "BBB", "AAA" })]
    public async Task Index_UsesRequestedSort(string sorting, string[] expected)
    {
        Mock<IInvestmentService> service = new();
        service.Setup(x => x.GetAllAssets(null, null)).Returns(new List<AssetsResponseModel>
        {
            Asset(2, "BBB", "Beta"), Asset(1, "AAA", "Alpha")
        }.BuildMockQuery());
        service.Setup(x => x.GetSimulationStatusAsync("user")).ReturnsAsync(1);
        service.Setup(x => x.GetAssetsPerformanceAsync(1, It.IsAny<IEnumerable<int>>()))
            .ReturnsAsync(new Dictionary<int, decimal> { [1] = 0m, [2] = 0m });
        InvestmentController controller = new(service.Object, NullLogger<InvestmentController>.Instance);
        ControllerTestHelpers.SetUser(controller, "user");

        ViewResult result = (ViewResult)await controller.Index(null, null, sorting);

        Assert.That(((IEnumerable<AssetsViewModel>)result.Model!).Select(x => x.Ticker), Is.EqualTo(expected));
    }

    [Test]
    public async Task Details_HandlesMissingUserAssetAndEvents()
    {
        Mock<IInvestmentService> service = new();
        InvestmentController controller = new(service.Object, NullLogger<InvestmentController>.Instance);
        ControllerTestHelpers.SetUser(controller, null);
        Assert.That(await controller.Details("ABC"), Is.TypeOf<UnauthorizedResult>());
        ControllerTestHelpers.SetUser(controller, "user");
        service.Setup(x => x.GetAssetAsync("MISSING")).ReturnsAsync((AssetsResponseModel?)null);
        Assert.That(await controller.Details("MISSING"), Is.TypeOf<NotFoundResult>());
        service.Setup(x => x.GetAssetAsync("ABC")).ReturnsAsync(Asset(1, "ABC", "Alpha"));
        service.Setup(x => x.GetSimulationStatusAsync("user")).ReturnsAsync(0);
        service.Setup(x => x.GetAllEventsAsync(1, 1)).ReturnsAsync(Array.Empty<EventResponseModel>());
        Assert.That(await controller.Details("ABC"), Is.TypeOf<NotFoundResult>());
        service.Verify(x => x.GetAllEventsAsync(1, 1), Times.Once);
    }

    [Test]
    public async Task Details_MapsAssetAndEventsWithAndWithoutPortfolio()
    {
        Mock<IInvestmentService> service = new();
        AssetsResponseModel asset = Asset(1, "ABC", "Alpha");
        EventResponseModel[] events = [new() { Id = 3, Title = "News" }];
        service.Setup(x => x.GetAssetAsync("ABC")).ReturnsAsync(asset);
        service.Setup(x => x.GetSimulationStatusAsync("user")).ReturnsAsync(0);
        service.Setup(x => x.GetAllEventsAsync(1, 1)).ReturnsAsync(events);
        service.Setup(x => x.IsBullishVolumeAsync("ABC", 1)).ReturnsAsync(true);
        service.Setup(x => x.GetAssetPerformanceAsync("ABC", 1)).ReturnsAsync(12.5m);
        service.Setup(x => x.PortfolioExistsAsync("user")).ReturnsAsync(false);
        InvestmentController controller = new(service.Object, NullLogger<InvestmentController>.Instance);
        ControllerTestHelpers.SetUser(controller, "user");

        ViewResult noPortfolio = (ViewResult)await controller.Details("ABC");
        DetailsViewModel noPortfolioModel = (DetailsViewModel)noPortfolio.Model!;
        Assert.That(noPortfolioModel.Ticker, Is.EqualTo("ABC"));
        Assert.That(noPortfolioModel.Events, Is.SameAs(events));
        Assert.That(noPortfolioModel.IsBullishVolume, Is.True);
        Assert.That(noPortfolioModel.PerformancePercent, Is.EqualTo(12.5m));
        Assert.That(noPortfolioModel.CurrentDay, Is.EqualTo(0));
        Assert.That(noPortfolioModel.PortfolioExists, Is.False);
        service.Verify(x => x.GetHoldingsAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);

        service.Setup(x => x.PortfolioExistsAsync("user")).ReturnsAsync(true);
        service.Setup(x => x.GetHoldingsAsync("user", "ABC")).ReturnsAsync(new HoldingsResponseModel { AvailableCash = 42m, OwnedShares = 2m });
        service.Setup(x => x.IsInWatchlistAsync("user", "ABC")).ReturnsAsync(true);
        ViewResult hasPortfolio = (ViewResult)await controller.Details("ABC");
        DetailsViewModel portfolioModel = (DetailsViewModel)hasPortfolio.Model!;
        Assert.That(portfolioModel.PortfolioExists, Is.True);
        Assert.That(portfolioModel.AvailableCash, Is.EqualTo(42m));
        Assert.That(portfolioModel.OwnedShares, Is.EqualTo(2m));
        Assert.That(portfolioModel.IsInWatchlist, Is.True);
        Assert.That(portfolioModel.PerformancePercent, Is.EqualTo(12.5m));
        service.Verify(x => x.GetAssetPerformanceAsync("ABC", 1), Times.Exactly(2));
    }

    [Test]
    public async Task Index_PerformanceSortsAreStableAndDefaultMissingValuesToZero()
    {
        Mock<IInvestmentService> service = new();
        service.Setup(x => x.GetAllAssets(null, null)).Returns(new List<AssetsResponseModel>
        {
            Asset(3, "CCC", "Gamma"), Asset(2, "BBB", "Beta"), Asset(1, "AAA", "Alpha")
        }.BuildMockQuery());
        service.Setup(x => x.GetSimulationStatusAsync("user")).ReturnsAsync(4);
        service.Setup(x => x.GetAssetsPerformanceAsync(4, It.IsAny<IEnumerable<int>>()))
            .ReturnsAsync(new Dictionary<int, decimal> { [3] = 5m, [1] = 5m });
        InvestmentController controller = new(service.Object, NullLogger<InvestmentController>.Instance);
        ControllerTestHelpers.SetUser(controller, "user");

        ViewResult ascending = (ViewResult)await controller.Index(null, null, "PerformanceAsc");
        AssetsViewModel[] ascModels = ((IEnumerable<AssetsViewModel>)ascending.Model!).ToArray();
        Assert.That(ascModels.Select(x => x.Ticker), Is.EqualTo(new[] { "BBB", "AAA", "CCC" }));
        Assert.That(ascModels.Select(x => x.PerformancePercent), Is.EqualTo(new[] { 0m, 5m, 5m }));

        ViewResult descending = (ViewResult)await controller.Index(null, null, "PerformanceDesc");
        Assert.That(((IEnumerable<AssetsViewModel>)descending.Model!).Select(x => x.Ticker), Is.EqualTo(new[] { "AAA", "CCC", "BBB" }));
        service.Verify(x => x.GetAssetsPerformanceAsync(4, It.Is<IEnumerable<int>>(ids => ids.OrderBy(id => id).SequenceEqual(new[] { 1, 2, 3 }))), Times.Exactly(2));
    }

    [Test]
    public async Task Portfolio_RequiresUserHandlesMissingDataAndMapsMetrics()
    {
        Mock<IInvestmentService> service = new();
        InvestmentController controller = new(service.Object, NullLogger<InvestmentController>.Instance);
        ControllerTestHelpers.SetUser(controller, null);
        Assert.That(await controller.Portfolio(), Is.TypeOf<UnauthorizedResult>());

        ControllerTestHelpers.SetUser(controller, "user");
        service.Setup(x => x.GetOrCreatePortfolioGuidAsync("user")).ReturnsAsync("p1");
        service.Setup(x => x.GetPortfolioAsync("p1")).ReturnsAsync((PortfolioResponseModel?)null);
        Assert.That(await controller.Portfolio(), Is.TypeOf<NotFoundResult>());

        PortfolioResponseModel portfolio = new()
        {
            Balance = 20m,
            PortfolioStocks = [new PortfolioStockResponseModel { StockId = 4, Ticker = "ABC", SharesOwned = 2m }],
            Transactions = [new TransactionResponseModel { Ticker = "ABC", Shares = 2m, TotalValue = 10m }]
        };
        service.Setup(x => x.GetPortfolioAsync("p1")).ReturnsAsync(portfolio);
        service.Setup(x => x.GetSimulationStatusAsync("p1")).ReturnsAsync(3);
        service.Setup(x => x.CalculatePortfolioMetricsAsync(portfolio, 3)).ReturnsAsync(new PortfolioMetricsResponseModel { HoldingsValue = 15m, TotalPortfolioValue = 35m });
        PortfolioHoldingsHistoryResponseModel[] history = [
            new() { PortfolioGuid = "p1", Day = 1, HoldingsValue = 10m },
            new() { PortfolioGuid = "p1", Day = 3, HoldingsValue = 15m }
        ];
        service.Setup(x => x.GetOrUpdateHoldingsHistoryAsync("p1", 3, 15m)).ReturnsAsync(history);
        ViewResult result = (ViewResult)await controller.Portfolio();
        PortfolioViewModel model = (PortfolioViewModel)result.Model!;
        Assert.That(model.Day, Is.EqualTo(3));
        Assert.That(model.Balance, Is.EqualTo(20m));
        Assert.That(model.HoldingsValue, Is.EqualTo(15m));
        Assert.That(model.TotalPortfolioValue, Is.EqualTo(35m));
        Assert.That(model.PortfolioStocks.Single().Ticker, Is.EqualTo("ABC"));
        Assert.That(model.Transactions.Single().TotalValue, Is.EqualTo(10m));
        Assert.That(model.HoldingsHistory.Select(x => x.Day), Is.EqualTo(new[] { 1, 3 }));
        Assert.That(model.HoldingsHistory.Last().HoldingsValue, Is.EqualTo(15m));
        service.Verify(x => x.GetOrUpdateHoldingsHistoryAsync("p1", 3, 15m), Times.Once);
    }

    [Test]
    public async Task AdvanceDay_HandlesUnauthorizedMaxAndFinalDayMessages()
    {
        Mock<IInvestmentService> service = new();
        InvestmentController controller = new(service.Object, NullLogger<InvestmentController>.Instance);
        ControllerTestHelpers.SetUser(controller, null);
        Assert.That(await controller.AdvanceDay(), Is.TypeOf<UnauthorizedResult>());
        ControllerTestHelpers.SetUser(controller, "user");
        service.Setup(x => x.GetSimulationStatusAsync("user")).ReturnsAsync(10);
        RedirectToActionResult maxResult = (RedirectToActionResult)await controller.AdvanceDay();
        Assert.That(controller.TempData["ErrorMessage"], Is.EqualTo("Simulation is already at Day 10!"));
        service.Verify(x => x.AdvanceDayAsync(It.IsAny<string>()), Times.Never);
        service.Setup(x => x.GetSimulationStatusAsync("user")).ReturnsAsync(9);
        service.Setup(x => x.AdvanceDayAsync("user")).ReturnsAsync(10);
        RedirectToActionResult finalResult = (RedirectToActionResult)await controller.AdvanceDay();
        Assert.That(maxResult.ActionName, Is.EqualTo("Portfolio"));
        Assert.That(finalResult.ActionName, Is.EqualTo("Portfolio"));
        Assert.That(controller.TempData["SuccessMessage"], Is.EqualTo("You have reached Day 10! Simulation complete."));
    }

    [Test]
    public async Task ResetSimulation_HandlesUnauthenticatedMissingAndExceptionCases()
    {
        Mock<IInvestmentService> service = new();
        InvestmentController controller = new(service.Object, NullLogger<InvestmentController>.Instance);
        ControllerTestHelpers.SetUser(controller, null);
        RedirectToPageResult login = (RedirectToPageResult)await controller.ResetSimulation();
        Assert.That(login.PageName, Is.EqualTo("/Account/Login"));
        ControllerTestHelpers.SetUser(controller, "user");
        service.Setup(x => x.PortfolioExistsAsync("user")).ReturnsAsync(false);
        Assert.That(await controller.ResetSimulation(), Is.TypeOf<NotFoundResult>());
        service.Setup(x => x.PortfolioExistsAsync("user")).ReturnsAsync(true);
        service.Setup(x => x.ResetSimulationAsync("user")).Returns(Task.CompletedTask);
        RedirectToActionResult success = (RedirectToActionResult)await controller.ResetSimulation();
        Assert.That(success.ActionName, Is.EqualTo("Portfolio"));
        Assert.That(controller.TempData["SuccessMessage"], Is.EqualTo("Simulation has been reset to Day 1."));
        service.Setup(x => x.ResetSimulationAsync("user")).ThrowsAsync(new InvalidOperationException());
        RedirectToActionResult result = (RedirectToActionResult)await controller.ResetSimulation();
        Assert.That(result.ActionName, Is.EqualTo("Portfolio"));
        Assert.That(controller.TempData["ErrorMessage"], Is.EqualTo("Something went wrong while resetting the simulation! Please try again."));
    }
}