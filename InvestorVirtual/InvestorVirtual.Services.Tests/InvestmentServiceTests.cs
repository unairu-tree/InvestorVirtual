namespace InvestorVirtual.Services.Tests;

using InvestorVirtual.Data.Models;
using InvestorVirtual.Data.Repository.Contracts;
using InvestorVirtual.Services.Core;
using InvestorVirtual.Services.Core.Data.Investment.Request;
using InvestorVirtual.Services.Core.Data.Investment.Response;
using Microsoft.EntityFrameworkCore.Storage;
using MockQueryable;
using MockQueryable.Moq;
using Moq;

public class InvestmentServiceTests
{
    private static Stock MakeStock(int id, string ticker, string name = "Company", string sector = "Technology") => new()
    {
        Id = id,
        Ticker = ticker,
        CompanyName = name,
        Sector = sector,
        ShortDescription = $"{name} description",
        LogoPath = $"{ticker}.png"
    };

    private static InvestmentService CreateService(
        Mock<IStockRepository>? stocks = null,
        Mock<IEventRepository>? events = null,
        Mock<IPortfolioStockRepository>? portfolioStocks = null,
        Mock<IPortfolioRepository>? portfolios = null,
        Mock<ITransactionRepository>? transactions = null,
        Mock<IPortfolioHoldingsHistoryRepository>? holdingsHistory = null) => new(
            (stocks ?? new()).Object, (events ?? new()).Object, (portfolioStocks ?? new()).Object,
            (portfolios ?? new()).Object, (transactions ?? new()).Object, (holdingsHistory ?? new()).Object);

    [Test]
    public async Task AssetQueries_FilterNormalizeAndProject()
    {
        List<Stock> data = [MakeStock(1, "ABC", "Alpha Bank", "Finance"), MakeStock(2, "XYZ", "Xylophone", "Technology")];
        Mock<IStockRepository> repository = new();
        repository.Setup(x => x.AllAsNoTracking()).Returns(data.AsQueryable().BuildMock());
        InvestmentService service = CreateService(stocks: repository);

        var filtered = service.GetAllAssets(" alpha ", "fin").ToArray();
        var byTicker = await service.GetAssetAsync(" abc ");
        var missing = await service.GetAssetAsync("nope");

        Assert.That(filtered.Select(x => x.Id), Is.EqualTo(new[] { 1 }));
        Assert.That(filtered[0].ShortDescription, Is.EqualTo("Alpha Bank description"));
        Assert.That(filtered[0].LogoPath, Is.EqualTo("ABC.png"));
        Assert.That(byTicker?.Ticker, Is.EqualTo("ABC"));
        Assert.That(missing, Is.Null);
        Assert.That(service.GetAllAssets(null, " ").Count(), Is.EqualTo(2));
    }

    [Test]
    public async Task Events_AreOrderedLimitedAndBullishUsesLatestTwoPrices()
    {
        Stock stock = MakeStock(1, "ABC");
        List<Event> data = [
            new() { Id = 3, StockId = 1, Stock = stock, Date = new DateTime(2026, 1, 3), Title = "Third", Price = new Price { PriceValue = 15m } },
            new() { Id = 2, StockId = 1, Stock = stock, Date = new DateTime(2026, 1, 2), Title = "Second", Price = new Price { PriceValue = 10m } },
            new() { Id = 1, StockId = 1, Stock = stock, Date = new DateTime(2026, 1, 1), Title = "First", Price = new Price { PriceValue = 8m } },
            new() { Id = 4, StockId = 2, Stock = MakeStock(2, "DEF"), Date = new DateTime(2026, 1, 4), Title = "Other", Price = new Price { PriceValue = 100m } }
        ];
        Mock<IEventRepository> repository = new();
        repository.Setup(x => x.AllAsNoTracking()).Returns(data.AsQueryable().BuildMock());
        InvestmentService service = CreateService(events: repository);

        var firstTwo = (await service.GetAllEventsAsync(1, 2)).ToArray();
        Assert.That(firstTwo.Select(x => x.Title), Is.EqualTo(new[] { "First", "Second" }));
        Assert.That(await service.IsBullishVolumeAsync("ABC", 3), Is.True);
        data.Single(x => x.Id == 3).Price.PriceValue = 5m;
        Assert.That(await service.IsBullishVolumeAsync("ABC", 3), Is.False);
        Assert.That(await service.IsBullishVolumeAsync("missing", 1), Is.True);
    }

    [Test]
    public async Task WatchlistToggleAndStateQueries_HandleCreateRemoveAndOwnedEntries()
    {
        Stock stock = MakeStock(1, "ABC");
        List<PortfolioStock> entries = [];
        Mock<IStockRepository> stockRepo = new();
        Mock<IPortfolioStockRepository> entriesRepo = new();
        stockRepo.Setup(x => x.AllAsNoTracking()).Returns(() => new[] { stock }.AsQueryable().BuildMock());
        entriesRepo.Setup(x => x.All()).Returns(() => entries.AsQueryable().BuildMock());
        entriesRepo.Setup(x => x.AllAsNoTracking()).Returns(() => entries.AsQueryable().BuildMock());
        entriesRepo.Setup(x => x.AddAsync(It.IsAny<PortfolioStock>())).Callback<PortfolioStock>(entry => { entry.Stock = stock; entries.Add(entry); }).Returns(Task.CompletedTask);
        entriesRepo.Setup(x => x.Remove(It.IsAny<PortfolioStock>())).Callback<PortfolioStock>(entry => { entries.Remove(entry); });
        entriesRepo.Setup(x => x.SaveChangesAsync()).ReturnsAsync(1);
        InvestmentService service = CreateService(stocks: stockRepo, portfolioStocks: entriesRepo);

        Assert.That(await service.ToggleWatchlistAsync("p1", " abc "), Is.True);
        Assert.That(entries.Single().IsInWatchlist, Is.True);
        Assert.That(await service.IsInWatchlistAsync("p1", "ABC"), Is.True);
        Assert.That(await service.IsOwnedAsync("p1", "ABC"), Is.False);
        Assert.That(await service.ToggleWatchlistAsync("p1", "ABC"), Is.False);
        Assert.That(entries, Is.Empty);
        entries.Add(new PortfolioStock { PortfolioGuid = "p1", StockId = 1, SharesOwned = 3m, IsInWatchlist = true, Stock = stock });
        Assert.That(await service.ToggleWatchlistAsync("p1", "ABC"), Is.False);
        Assert.That(entries.Single().SharesOwned, Is.EqualTo(3m));
        Assert.That(await service.IsOwnedAsync("p1", "ABC"), Is.True);
        Assert.That(await service.ToggleWatchlistAsync("p1", "missing"), Is.False);
    }

    [Test]
    public async Task PortfolioCreationExistenceAndHoldings_ReturnExpectedValues()
    {
        List<Portfolio> portfolios = [];
        Stock stock = MakeStock(1, "ABC");
        List<PortfolioStock> entries = [new() { PortfolioGuid = "p1", StockId = 1, Stock = stock, SharesOwned = 4m }];
        Mock<IPortfolioRepository> portfolioRepo = new();
        Mock<IPortfolioStockRepository> entryRepo = new();
        portfolioRepo.Setup(x => x.All()).Returns(() => portfolios.AsQueryable().BuildMock());
        portfolioRepo.Setup(x => x.AllAsNoTracking()).Returns(() => portfolios.AsQueryable().BuildMock());
        portfolioRepo.Setup(x => x.AddAsync(It.IsAny<Portfolio>())).Callback<Portfolio>(portfolios.Add).Returns(Task.CompletedTask);
        portfolioRepo.Setup(x => x.SaveChangesAsync()).ReturnsAsync(1);
        entryRepo.Setup(x => x.AllAsNoTracking()).Returns(() => entries.AsQueryable().BuildMock());
        InvestmentService service = CreateService(portfolios: portfolioRepo, portfolioStocks: entryRepo);

        Assert.That(await service.GetOrCreatePortfolioGuidAsync("p1"), Is.EqualTo("p1"));
        Assert.That(portfolios.Single().Balance, Is.EqualTo(10000m));
        Assert.That(portfolios.Single().Day, Is.EqualTo(1));
        Assert.That(await service.PortfolioExistsAsync("p1"), Is.True);
        HoldingsResponseModel holdings = await service.GetHoldingsAsync("p1", " abc ");
        Assert.That(holdings.OwnedShares, Is.EqualTo(4m));
        Assert.That(holdings.AvailableCash, Is.EqualTo(10000m));
        Assert.That(await service.PortfolioExistsAsync("absent"), Is.False);
    }

    [Test]
    public async Task CalculatePortfolioMetrics_UsesCurrentMilestonePriceAndBalance()
    {
        Stock stock = MakeStock(1, "ABC");
        List<Event> events = [
            new() { StockId = 1, Date = new DateTime(2026, 1, 1), Price = new Price { PriceValue = 10m } },
            new() { StockId = 1, Date = new DateTime(2026, 1, 2), Price = new Price { PriceValue = 12m } }
        ];
        Mock<IEventRepository> eventRepo = new();
        eventRepo.Setup(x => x.AllAsNoTracking()).Returns(events.AsQueryable().BuildMock());
        InvestmentService service = CreateService(events: eventRepo);
        PortfolioResponseModel portfolio = new()
        {
            Balance = 100m,
            PortfolioStocks = [new() { StockId = 1, Ticker = stock.Ticker, SharesOwned = 2m, IsOwned = true }]
        };

        var metrics = await service.CalculatePortfolioMetricsAsync(portfolio, 2);

        Assert.That(metrics.HoldingsValue, Is.EqualTo(24m));
        Assert.That(metrics.TotalPortfolioValue, Is.EqualTo(124m));
    }

    [Test]
    public async Task BuyStockAsync_ValidatesAndCompletesPurchaseAtomically()
    {
        Stock stock = MakeStock(1, "ABC");
        Portfolio portfolio = new() { Guid = "p1", Balance = 100m, Day = 2 };
        List<PortfolioStock> entries = [];
        List<Transaction> transactions = [];
        List<Event> events = [
            new() { StockId = 1, Date = DateTime.Today.AddDays(-1), Price = new Price { PriceValue = 9m } },
            new() { StockId = 1, Date = DateTime.Today, Price = new Price { PriceValue = 10m } }
        ];
        Mock<IStockRepository> stockRepo = new();
        Mock<IPortfolioRepository> portfolioRepo = new();
        Mock<IPortfolioStockRepository> entryRepo = new();
        Mock<ITransactionRepository> transactionRepo = new();
        Mock<IEventRepository> eventRepo = new();
        Mock<IDbContextTransaction> dbTransaction = new();
        stockRepo.Setup(x => x.AllAsNoTracking()).Returns(new[] { stock }.AsQueryable().BuildMock());
        portfolioRepo.Setup(x => x.AllAsNoTracking()).Returns(new[] { portfolio }.AsQueryable().BuildMock());
        portfolioRepo.Setup(x => x.All()).Returns(() => new[] { portfolio }.AsQueryable().BuildMock());
        portfolioRepo.Setup(x => x.BeginTransactionAsync()).ReturnsAsync(dbTransaction.Object);
        portfolioRepo.Setup(x => x.SaveChangesAsync()).ReturnsAsync(1);
        entryRepo.Setup(x => x.All()).Returns(() => entries.AsQueryable().BuildMock());
        entryRepo.Setup(x => x.AddAsync(It.IsAny<PortfolioStock>())).Callback<PortfolioStock>(entries.Add).Returns(Task.CompletedTask);
        transactionRepo.Setup(x => x.AddAsync(It.IsAny<Transaction>())).Callback<Transaction>(transactions.Add).Returns(Task.CompletedTask);
        eventRepo.Setup(x => x.AllAsNoTracking()).Returns(events.AsQueryable().BuildMock());
        dbTransaction.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        InvestmentService service = CreateService(stockRepo, eventRepo, entryRepo, portfolioRepo, transactionRepo);

        var invalid = await service.BuyStockAsync(new BuyStockRequestModel { Ticker = " ", Quantity = 1m, UserId = "p1" });
        Assert.That(invalid.ErrorMessage, Is.EqualTo("Invalid request."));
        var result = await service.BuyStockAsync(new BuyStockRequestModel { Ticker = " abc ", Quantity = 3m, UserId = "p1" });

        Assert.That(result.Success, Is.True);
        Assert.That(result.Message, Is.EqualTo("Bought 3 shares of ABC."));
        Assert.That(portfolio.Balance, Is.EqualTo(70m));
        Assert.That(entries.Single().SharesOwned, Is.EqualTo(3m));
        Assert.That(transactions.Single().IsBuyOrder, Is.True);
        Assert.That(transactions.Single().MilestoneStep, Is.EqualTo(2));
        dbTransaction.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task SellStockAsync_ValidatesAndCompletesSaleRemovingEmptyNonWatchlistedEntry()
    {
        Stock stock = MakeStock(1, "ABC");
        Portfolio portfolio = new() { Guid = "p1", Balance = 100m, Day = 1 };
        PortfolioStock entry = new() { PortfolioGuid = "p1", StockId = 1, Stock = stock, SharesOwned = 2m };
        List<PortfolioStock> entries = [entry];
        List<Transaction> transactions = [];
        List<Event> events = [new() { StockId = 1, Date = DateTime.Today, Price = new Price { PriceValue = 10m } }];
        Mock<IStockRepository> stockRepo = new();
        Mock<IPortfolioRepository> portfolioRepo = new();
        Mock<IPortfolioStockRepository> entryRepo = new();
        Mock<ITransactionRepository> transactionRepo = new();
        Mock<IEventRepository> eventRepo = new();
        Mock<IDbContextTransaction> dbTransaction = new();
        stockRepo.Setup(x => x.AllAsNoTracking()).Returns(new[] { stock }.AsQueryable().BuildMock());
        portfolioRepo.Setup(x => x.AllAsNoTracking()).Returns(new[] { portfolio }.AsQueryable().BuildMock());
        portfolioRepo.Setup(x => x.All()).Returns(() => new[] { portfolio }.AsQueryable().BuildMock());
        portfolioRepo.Setup(x => x.BeginTransactionAsync()).ReturnsAsync(dbTransaction.Object);
        portfolioRepo.Setup(x => x.SaveChangesAsync()).ReturnsAsync(1);
        entryRepo.Setup(x => x.All()).Returns(() => entries.AsQueryable().BuildMock());
        entryRepo.Setup(x => x.Remove(entry)).Callback(() => entries.Remove(entry));
        transactionRepo.Setup(x => x.AddAsync(It.IsAny<Transaction>())).Callback<Transaction>(transactions.Add).Returns(Task.CompletedTask);
        eventRepo.Setup(x => x.AllAsNoTracking()).Returns(events.AsQueryable().BuildMock());
        dbTransaction.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        InvestmentService service = CreateService(stockRepo, eventRepo, entryRepo, portfolioRepo, transactionRepo);

        var result = await service.SellStockAsync(new SellStockRequestModel { Ticker = "abc", Quantity = 2m, UserId = "p1" });

        Assert.That(result.Success, Is.True);
        Assert.That(result.Message, Is.EqualTo("Sold 2 shares of ABC."));
        Assert.That(portfolio.Balance, Is.EqualTo(120m));
        Assert.That(entries, Is.Empty);
        Assert.That(transactions.Single().IsBuyOrder, Is.False);
        dbTransaction.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task SimulationStatusAdvanceAndReset_RespectBoundsAndClearPortfolioState()
    {
        Portfolio portfolio = new() { Guid = "p1", Balance = 50m, Day = 9 };
        List<Portfolio> portfolios = [portfolio];
        List<PortfolioStock> entries = [new() { PortfolioGuid = "p1", StockId = 1 }];
        List<Transaction> transactions = [new() { PortfolioId = "p1" }];
        List<PortfolioHoldingsHistory> holdingsHistory = [
            new() { PortfolioGuid = "p1", Day = 1, HoldingsValue = 15m },
            new() { PortfolioGuid = "other", Day = 2, HoldingsValue = 99m }
        ];
        Mock<IPortfolioRepository> portfolioRepo = new();
        Mock<IPortfolioStockRepository> entryRepo = new();
        Mock<ITransactionRepository> transactionRepo = new();
        Mock<IPortfolioHoldingsHistoryRepository> historyRepo = new();
        portfolioRepo.Setup(x => x.AllAsNoTracking()).Returns(() => portfolios.AsQueryable().BuildMock());
        portfolioRepo.Setup(x => x.All()).Returns(() => portfolios.AsQueryable().BuildMock());
        portfolioRepo.Setup(x => x.SaveChangesAsync()).ReturnsAsync(1);
        entryRepo.Setup(x => x.All()).Returns(() => entries.AsQueryable().BuildMock());
        transactionRepo.Setup(x => x.All()).Returns(() => transactions.AsQueryable().BuildMock());
        entryRepo.Setup(x => x.RemoveRange(It.IsAny<IEnumerable<PortfolioStock>>())).Callback<IEnumerable<PortfolioStock>>(items => entries.RemoveAll(items.Contains));
        transactionRepo.Setup(x => x.RemoveRange(It.IsAny<IEnumerable<Transaction>>())).Callback<IEnumerable<Transaction>>(items => transactions.RemoveAll(items.Contains));
        historyRepo.Setup(x => x.All()).Returns(() => holdingsHistory.AsQueryable().BuildMock());
        historyRepo.Setup(x => x.RemoveRange(It.IsAny<IEnumerable<PortfolioHoldingsHistory>>()))
            .Callback<IEnumerable<PortfolioHoldingsHistory>>(items => holdingsHistory.RemoveAll(items.Contains));
        InvestmentService service = CreateService(portfolios: portfolioRepo, portfolioStocks: entryRepo,
            transactions: transactionRepo, holdingsHistory: historyRepo);

        Assert.That(await service.GetSimulationStatusAsync("p1"), Is.EqualTo(9));
        Assert.That(await service.AdvanceDayAsync("p1"), Is.EqualTo(10));
        Assert.That(await service.AdvanceDayAsync("p1"), Is.EqualTo(10));
        await service.ResetSimulationAsync("p1");
        Assert.That(portfolio.Day, Is.EqualTo(1));
        Assert.That(portfolio.Balance, Is.EqualTo(10000m));
        Assert.That(entries, Is.Empty);
        Assert.That(transactions, Is.Empty);
        Assert.That(holdingsHistory, Has.Count.EqualTo(1));
        Assert.That(holdingsHistory.Single().PortfolioGuid, Is.EqualTo("other"));
        historyRepo.Verify(x => x.RemoveRange(It.Is<IEnumerable<PortfolioHoldingsHistory>>(items => items.Count() == 1)), Times.Once);
        Assert.That(await service.AdvanceDayAsync("missing"), Is.EqualTo(0));
    }

    [Test]
    public async Task GetAssetsPerformanceAsync_CalculatesPercentagesAndHandlesMissingOrInvalidHistory()
    {
        List<Event> events = [
            new() { Id = 2, StockId = 1, Date = new DateTime(2026, 1, 2), Price = new Price { PriceValue = 110m } },
            new() { Id = 1, StockId = 1, Date = new DateTime(2026, 1, 1), Price = new Price { PriceValue = 100m } },
            new() { Id = 3, StockId = 2, Date = new DateTime(2026, 1, 1), Price = new Price { PriceValue = 5m } },
            new() { Id = 5, StockId = 3, Date = new DateTime(2026, 1, 2), Price = new Price { PriceValue = 20m } },
            new() { Id = 4, StockId = 3, Date = new DateTime(2026, 1, 1), Price = new Price { PriceValue = 0m } },
            new() { Id = 7, StockId = 4, Date = new DateTime(2026, 1, 2), Price = new Price { PriceValue = 50m } },
            new() { Id = 6, StockId = 4, Date = new DateTime(2026, 1, 1), Price = new Price { PriceValue = 100m } },
            new() { Id = 8, StockId = 5, Date = new DateTime(2026, 1, 3), Price = new Price { PriceValue = 1000m } }
        ];
        Mock<IEventRepository> eventRepo = new();
        eventRepo.Setup(x => x.AllAsNoTracking()).Returns(events.AsQueryable().BuildMock());
        InvestmentService service = CreateService(events: eventRepo);

        Dictionary<int, decimal> result = await service.GetAssetsPerformanceAsync(2, [1, 2, 3, 4, 99, 0, -1, 1]);
        Dictionary<int, decimal> dayOne = await service.GetAssetsPerformanceAsync(1, [1, 1, 0]);
        Dictionary<int, decimal> invalidIds = await service.GetAssetsPerformanceAsync(3, [0, -2]);
        Dictionary<int, decimal> allAssets = await service.GetAssetsPerformanceAsync(2);

        Assert.Multiple(() =>
        {
            Assert.That(result[1], Is.EqualTo(10m));
            Assert.That(result[2], Is.EqualTo(0m));
            Assert.That(result[3], Is.EqualTo(0m));
            Assert.That(result[4], Is.EqualTo(-50m));
            Assert.That(result[99], Is.EqualTo(0m));
            Assert.That(result.ContainsKey(0), Is.False);
            Assert.That(dayOne, Is.EquivalentTo(new Dictionary<int, decimal> { [1] = 0m, [0] = 0m }));
            Assert.That(invalidIds, Is.Empty);
            Assert.That(allAssets[1], Is.EqualTo(10m));
            Assert.That(allAssets[5], Is.EqualTo(0m));
            Assert.That(allAssets[4], Is.EqualTo(-50m));
        });
    }

    [Test]
    public async Task GetAssetPerformanceAsync_NormalizesTickerAndReturnsZeroForInvalidOrMissingData()
    {
        Stock stock = MakeStock(1, "ABC");
        List<Stock> stocks = [stock];
        List<Event> events = [
            new() { Id = 2, StockId = 1, Date = new DateTime(2026, 1, 2), Price = new Price { PriceValue = 125m } },
            new() { Id = 1, StockId = 1, Date = new DateTime(2026, 1, 1), Price = new Price { PriceValue = 100m } }
        ];
        Mock<IStockRepository> stockRepo = new();
        Mock<IEventRepository> eventRepo = new();
        stockRepo.Setup(x => x.AllAsNoTracking()).Returns(() => stocks.AsQueryable().BuildMock());
        eventRepo.Setup(x => x.AllAsNoTracking()).Returns(events.AsQueryable().BuildMock());
        InvestmentService service = CreateService(stocks: stockRepo, events: eventRepo);

        Assert.That(await service.GetAssetPerformanceAsync(" abc ", 2), Is.EqualTo(25m));
        Assert.That(await service.GetAssetPerformanceAsync("missing", 2), Is.EqualTo(0m));
        Assert.That(await service.GetAssetPerformanceAsync("ABC", 1), Is.EqualTo(0m));
        Assert.That(await service.GetAssetPerformanceAsync(" ", 5), Is.EqualTo(0m));
    }
}