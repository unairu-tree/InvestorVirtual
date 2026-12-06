namespace InvestorVirtual.Services.Tests;

using InvestorVirtual.Data.Models;
using InvestorVirtual.Data.Repository.Contracts;
using InvestorVirtual.Services.Core;
using MockQueryable;
using MockQueryable.Moq;
using Moq;

public class HomeServiceTests
{
    [Test]
    public async Task GetAssetShowcasesAsync_ReturnsAtMostTenAssetsOrderedByIdAndProjected()
    {
        List<Stock> stocks = Enumerable.Range(1, 12)
            .Reverse()
            .Select(id => new Stock
            {
                Id = id,
                Ticker = $"T{id}",
                LogoPath = $"logo-{id}.png",
                CompanyName = $"Company {id}",
                Sector = "Technology",
                ShortDescription = "Description"
            })
            .ToList();
        Mock<IStockRepository> repository = new();
        repository.Setup(r => r.AllAsNoTracking()).Returns(stocks.AsQueryable().BuildMock());

        HomeService service = new(repository.Object);
        var result = (await service.GetAssetShowcasesAsync()).ToArray();

        Assert.That(result, Has.Length.EqualTo(10));
        Assert.That(result.Select(x => x.Ticker), Is.EqualTo(Enumerable.Range(1, 10).Select(id => $"T{id}")));
        Assert.That(result.Select(x => x.LogoPath), Is.EqualTo(Enumerable.Range(1, 10).Select(id => $"logo-{id}.png")));
    }
}