namespace InvestorVirtual.Services.Tests;

using InvestorVirtual.Data.Models;
using InvestorVirtual.Data.Repository.Contracts;
using InvestorVirtual.Services.Core;
using InvestorVirtual.Services.Core.Data.Investment.Response;
using MockQueryable;
using MockQueryable.Moq;
using Moq;

public class InvestmentServiceHoldingsHistoryTests
{
    private static InvestmentService CreateService(
        Mock<IPortfolioHoldingsHistoryRepository>? history = null,
        Mock<IPortfolioRepository>? portfolios = null,
        Mock<IPortfolioStockRepository>? portfolioStocks = null,
        Mock<ITransactionRepository>? transactions = null) => new(
            Mock.Of<IStockRepository>(),
            Mock.Of<IEventRepository>(),
            (portfolioStocks ?? new()).Object,
            (portfolios ?? new()).Object,
            (transactions ?? new()).Object,
            (history ?? new()).Object);

    [TestCase(null, 1)]
    [TestCase(" ", 1)]
    [TestCase("p1", 0)]
    [TestCase("p1", 11)]
    public async Task GetOrUpdateHoldingsHistoryAsync_InvalidGuidOrDayReturnsEmptyWithoutRepositoryCalls(string? guid, int day)
    {
        Mock<IPortfolioHoldingsHistoryRepository> history = new();
        InvestmentService service = CreateService(history: history);

        IEnumerable<PortfolioHoldingsHistoryResponseModel> result =
            await service.GetOrUpdateHoldingsHistoryAsync(guid!, day, 123m);

        Assert.That(result, Is.Empty);
        history.Verify(x => x.All(), Times.Never);
        history.Verify(x => x.AddAsync(It.IsAny<PortfolioHoldingsHistory>()), Times.Never);
        history.Verify(x => x.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public async Task GetOrUpdateHoldingsHistoryAsync_AddsSnapshotAndReturnsHistoryUpToRequestedDay()
    {
        List<PortfolioHoldingsHistory> entries = [
            new() { Id = 1, PortfolioGuid = "p1", Day = 1, HoldingsValue = 10m },
            new() { Id = 2, PortfolioGuid = "other", Day = 2, HoldingsValue = 999m },
            new() { Id = 3, PortfolioGuid = "p1", Day = 3, HoldingsValue = 30m }
        ];
        Mock<IPortfolioHoldingsHistoryRepository> history = new();
        history.Setup(x => x.All()).Returns(() => entries.AsQueryable().BuildMock());
        history.Setup(x => x.AllAsNoTracking()).Returns(() => entries.AsQueryable().BuildMock());
        history.Setup(x => x.AddAsync(It.IsAny<PortfolioHoldingsHistory>()))
            .Callback<PortfolioHoldingsHistory>(entries.Add).Returns(Task.CompletedTask);
        history.Setup(x => x.SaveChangesAsync()).ReturnsAsync(1);
        InvestmentService service = CreateService(history: history);

        IEnumerable<PortfolioHoldingsHistoryResponseModel> result =
            await service.GetOrUpdateHoldingsHistoryAsync("p1", 2, 20m);
        PortfolioHoldingsHistoryResponseModel[] resultArray = result.ToArray();

        Assert.That(entries.Single(x => x.PortfolioGuid == "p1" && x.Day == 2).HoldingsValue, Is.EqualTo(20m));
        Assert.That(resultArray.Select(x => x.Day), Is.EqualTo(new[] { 1, 2 }));
        Assert.That(resultArray.Select(x => x.HoldingsValue), Is.EqualTo(new[] { 10m, 20m }));
        Assert.That(resultArray.All(x => x.PortfolioGuid == "p1"), Is.True);
        history.Verify(x => x.AddAsync(It.Is<PortfolioHoldingsHistory>(entry =>
            entry.PortfolioGuid == "p1" && entry.Day == 2 && entry.HoldingsValue == 20m)), Times.Once);
        history.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Test]
    public async Task GetOrUpdateHoldingsHistoryAsync_UpdatesExistingSnapshotAndReturnsAscendingHistory()
    {
        PortfolioHoldingsHistory snapshot = new() { Id = 1, PortfolioGuid = "p1", Day = 3, HoldingsValue = 25m };
        List<PortfolioHoldingsHistory> entries = [
            new() { Id = 2, PortfolioGuid = "p1", Day = 1, HoldingsValue = 5m },
            snapshot,
            new() { Id = 3, PortfolioGuid = "p1", Day = 4, HoldingsValue = 40m }
        ];
        Mock<IPortfolioHoldingsHistoryRepository> history = new();
        history.Setup(x => x.All()).Returns(() => entries.AsQueryable().BuildMock());
        history.Setup(x => x.AllAsNoTracking()).Returns(() => entries.AsQueryable().BuildMock());
        history.Setup(x => x.SaveChangesAsync()).ReturnsAsync(1);
        InvestmentService service = CreateService(history: history);

        IEnumerable<PortfolioHoldingsHistoryResponseModel> result =
            await service.GetOrUpdateHoldingsHistoryAsync("p1", 3, 35m);

        Assert.That(snapshot.HoldingsValue, Is.EqualTo(35m));
        history.Verify(x => x.Update(snapshot), Times.Once);
        history.Verify(x => x.AddAsync(It.IsAny<PortfolioHoldingsHistory>()), Times.Never);
        history.Verify(x => x.SaveChangesAsync(), Times.Once);
        PortfolioHoldingsHistoryResponseModel[] ordered = result.ToArray();
        Assert.That(ordered.Select(x => x.Day), Is.EqualTo(new[] { 1, 3 }));
        Assert.That(ordered.Select(x => x.HoldingsValue), Is.EqualTo(new[] { 5m, 35m }));
    }

    [Test]
    public async Task ResetSimulationAsync_RemovesHoldingsHistoryWithOtherSimulationData()
    {
        Portfolio portfolio = new() { Guid = "p1", Balance = 40m, Day = 7 };
        List<Portfolio> portfolios = [portfolio];
        List<PortfolioStock> portfolioStocks = [new() { PortfolioGuid = "p1", StockId = 1 }];
        List<Transaction> transactions = [new() { PortfolioId = "p1" }];
        List<PortfolioHoldingsHistory> historyEntries = [
            new() { PortfolioGuid = "p1", Day = 1, HoldingsValue = 15m },
            new() { PortfolioGuid = "p1", Day = 7, HoldingsValue = 40m },
            new() { PortfolioGuid = "other", Day = 3, HoldingsValue = 99m }
        ];
        Mock<IPortfolioRepository> portfolioRepository = new();
        Mock<IPortfolioStockRepository> portfolioStockRepository = new();
        Mock<ITransactionRepository> transactionRepository = new();
        Mock<IPortfolioHoldingsHistoryRepository> historyRepository = new();
        portfolioRepository.Setup(x => x.All()).Returns(() => portfolios.AsQueryable().BuildMock());
        portfolioRepository.Setup(x => x.SaveChangesAsync()).ReturnsAsync(1);
        portfolioStockRepository.Setup(x => x.All()).Returns(() => portfolioStocks.AsQueryable().BuildMock());
        transactionRepository.Setup(x => x.All()).Returns(() => transactions.AsQueryable().BuildMock());
        historyRepository.Setup(x => x.All()).Returns(() => historyEntries.AsQueryable().BuildMock());
        portfolioStockRepository.Setup(x => x.RemoveRange(It.IsAny<IEnumerable<PortfolioStock>>()))
            .Callback<IEnumerable<PortfolioStock>>(items => portfolioStocks.RemoveAll(items.Contains));
        transactionRepository.Setup(x => x.RemoveRange(It.IsAny<IEnumerable<Transaction>>()))
            .Callback<IEnumerable<Transaction>>(items => transactions.RemoveAll(items.Contains));
        historyRepository.Setup(x => x.RemoveRange(It.IsAny<IEnumerable<PortfolioHoldingsHistory>>()))
            .Callback<IEnumerable<PortfolioHoldingsHistory>>(items => historyEntries.RemoveAll(items.Contains));
        InvestmentService service = CreateService(historyRepository, portfolioRepository, portfolioStockRepository, transactionRepository);

        await service.ResetSimulationAsync("p1");

        Assert.That(portfolio.Balance, Is.EqualTo(10000m));
        Assert.That(portfolio.Day, Is.EqualTo(1));
        Assert.That(portfolioStocks, Is.Empty);
        Assert.That(transactions, Is.Empty);
        Assert.That(historyEntries, Has.Count.EqualTo(1));
        Assert.That(historyEntries.Single().PortfolioGuid, Is.EqualTo("other"));
        historyRepository.Verify(x => x.RemoveRange(It.Is<IEnumerable<PortfolioHoldingsHistory>>(items => items.Count() == 2)), Times.Once);
        portfolioRepository.Verify(x => x.SaveChangesAsync(), Times.Once);
    }
}
