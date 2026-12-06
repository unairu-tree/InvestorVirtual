namespace InvestorVirtual.Services.Tests;

using InvestorVirtual.Data.Models;
using InvestorVirtual.Data.Repository.Contracts;
using InvestorVirtual.Services.Core;
using InvestorVirtual.Services.Core.Data.Administrator.Response;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using MockQueryable;
using MockQueryable.Moq;
using Moq;

public class AdministratorServiceTests
{
    private static Mock<UserManager<IdentityUser>> CreateUserManager(IEnumerable<IdentityUser> users)
    {
        Mock<IUserStore<IdentityUser>> store = new();
        Mock<UserManager<IdentityUser>> manager = new(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
        manager.Setup(x => x.Users).Returns(users.AsQueryable().BuildMock());
        return manager;
    }

    private static Mock<RoleManager<IdentityRole>> CreateRoleManager(IEnumerable<IdentityRole> roles)
    {
        Mock<IRoleStore<IdentityRole>> store = new();
        Mock<RoleManager<IdentityRole>> manager = new(
            store.Object, null!, null!, null!, null!);
        manager.Setup(x => x.Roles).Returns(roles.AsQueryable().BuildMock());
        return manager;
    }

    [Test]
    public void GetAnalyticsAsync_ReturnsCountsForAllRequiredEntities()
    {
        Mock<UserManager<IdentityUser>> users = CreateUserManager([new IdentityUser(), new IdentityUser()]);
        Mock<IStockRepository> stocks = new();
        Mock<IPortfolioStockRepository> portfolioStocks = new();
        Mock<ITransactionRepository> transactions = new();
        Mock<ILearningRepository> learning = new();
        stocks.Setup(x => x.AllAsNoTracking()).Returns(Enumerable.Range(1, 3).Select(i => new Stock { Id = i }).AsQueryable().BuildMock());
        portfolioStocks.Setup(x => x.AllAsNoTracking()).Returns(Enumerable.Range(1, 4).Select(_ => new PortfolioStock()).AsQueryable().BuildMock());
        transactions.Setup(x => x.AllAsNoTracking()).Returns(Enumerable.Range(1, 5).Select(_ => new Transaction()).AsQueryable().BuildMock());
        learning.Setup(x => x.AllAsNoTracking()).Returns(Enumerable.Range(1, 6).Select(_ => new LearningTerm()).AsQueryable().BuildMock());
        AdministratorService service = new(users.Object, CreateRoleManager([]).Object, stocks.Object,
            Mock.Of<IEventRepository>(), portfolioStocks.Object, transactions.Object, learning.Object, new MemoryCache(new MemoryCacheOptions()));

        AnalyticsResponseModel result = service.GetAnalyticsAsync();

        Assert.That(result.TotalUsers, Is.EqualTo(2));
        Assert.That(result.TotalAssets, Is.EqualTo(3));
        Assert.That(result.TotalInvestments, Is.EqualTo(4));
        Assert.That(result.TotalTransactions, Is.EqualTo(5));
        Assert.That(result.TotalLearningTerms, Is.EqualTo(6));
    }

    [Test]
    public async Task UserAndRoleListings_ProjectAndSortData()
    {
        List<IdentityUser> users = [
            new() { Id = "u1", Email = "z@example.com" },
            new() { Id = "u2", Email = "a@example.com" },
            new() { Id = "u3", Email = "m@example.com" },
            new() { Id = "u4", Email = "b@example.com" }
        ];
        Mock<UserManager<IdentityUser>> userManager = CreateUserManager(users);
        userManager.Setup(x => x.GetRolesAsync(It.IsAny<IdentityUser>())).ReturnsAsync((IdentityUser u) => u.Id switch
        {
            "u1" => (IList<string>)["Other"], "u2" => (IList<string>)["User"],
            "u3" => (IList<string>)["Moderator"], _ => (IList<string>)[]
        });
        Mock<RoleManager<IdentityRole>> roleManager = CreateRoleManager([
            new() { Name = "User" }, new() { Name = null }, new() { Name = "Administrator" }
        ]);
        AdministratorService service = new(userManager.Object, roleManager.Object, Mock.Of<IStockRepository>(),
            Mock.Of<IEventRepository>(), Mock.Of<IPortfolioStockRepository>(), Mock.Of<ITransactionRepository>(),
            Mock.Of<ILearningRepository>(), new MemoryCache(new MemoryCacheOptions()));

        var listedUsers = (await service.GetUsersWithRolesAsync()).ToArray();
        var roleNames = (await service.GetRoleNamesAsync()).ToArray();

        Assert.That(listedUsers.Select(x => x.UserId), Is.EqualTo(new[] { "u3", "u2", "u4", "u1" }));
        Assert.That(listedUsers.Single(x => x.UserId == "u4").UserRole, Is.EqualTo("No Role"));
        Assert.That(listedUsers.Single(x => x.UserId == "u1").UserEmail, Is.EqualTo("z@example.com"));
        Assert.That(roleNames, Is.EqualTo(new[] { "Administrator", "User" }));
    }

    [Test]
    public async Task AssignRoleAsync_ValidatesSelfAndDependenciesAndCachesResult()
    {
        IdentityUser user = new() { Id = "target", Email = "target@example.com" };
        Mock<UserManager<IdentityUser>> userManager = CreateUserManager([user]);
        Mock<RoleManager<IdentityRole>> roleManager = CreateRoleManager([]);
        roleManager.Setup(x => x.RoleExistsAsync("Moderator")).ReturnsAsync(true);
        userManager.Setup(x => x.FindByIdAsync("target")).ReturnsAsync(user);
        userManager.Setup(x => x.GetRolesAsync(user)).ReturnsAsync((IList<string>)["User"]);
        userManager.Setup(x => x.RemoveFromRolesAsync(user, It.IsAny<IEnumerable<string>>())).ReturnsAsync(IdentityResult.Success);
        userManager.Setup(x => x.AddToRoleAsync(user, "Moderator")).ReturnsAsync(IdentityResult.Success);
        MemoryCache cache = new(new MemoryCacheOptions());
        AdministratorService service = new(userManager.Object, roleManager.Object, Mock.Of<IStockRepository>(),
            Mock.Of<IEventRepository>(), Mock.Of<IPortfolioStockRepository>(), Mock.Of<ITransactionRepository>(),
            Mock.Of<ILearningRepository>(), cache);

        Assert.That(await service.AssignRoleAsync(" ", "Moderator", null), Is.False);
        Assert.That(await service.AssignRoleAsync("target", "Moderator", "target"), Is.False);
        userManager.Verify(x => x.FindByIdAsync(It.IsAny<string>()), Times.Never);
        Assert.That(await service.AssignRoleAsync("missing", "Moderator", null), Is.False);
        userManager.Setup(x => x.FindByIdAsync("target")).ReturnsAsync(user);
        Assert.That(await service.AssignRoleAsync("target", "Missing", null), Is.False);
        Assert.That(await service.AssignRoleAsync("target", "Moderator", null), Is.True);
        Assert.That(cache.TryGetValue("ReassignedUser_target", out bool cached) && cached, Is.True);
        userManager.Verify(x => x.RemoveFromRolesAsync(user, It.IsAny<IEnumerable<string>>()), Times.Once);
        userManager.Verify(x => x.AddToRoleAsync(user, "Moderator"), Times.Once);
    }

    [Test]
    public async Task DeleteUserAsync_PreventsSelfDeleteAndCachesSuccessfulDelete()
    {
        IdentityUser user = new() { Id = "target" };
        Mock<UserManager<IdentityUser>> userManager = CreateUserManager([user]);
        userManager.Setup(x => x.FindByIdAsync("target")).ReturnsAsync(user);
        userManager.Setup(x => x.DeleteAsync(user)).ReturnsAsync(IdentityResult.Success);
        MemoryCache cache = new(new MemoryCacheOptions());
        AdministratorService service = new(userManager.Object, CreateRoleManager([]).Object, Mock.Of<IStockRepository>(),
            Mock.Of<IEventRepository>(), Mock.Of<IPortfolioStockRepository>(), Mock.Of<ITransactionRepository>(),
            Mock.Of<ILearningRepository>(), cache);

        Assert.That(await service.DeleteUserAsync("target", "target"), Is.False);
        Assert.That(await service.DeleteUserAsync("target", null), Is.True);
        Assert.That(cache.TryGetValue("DeletedUser_target", out bool cached) && cached, Is.True);
        userManager.Verify(x => x.DeleteAsync(user), Times.Once);
    }

    [Test]
    public async Task AssetManagement_IncludesDeletedAndSoftDeletesRecoversOrPermanentlyRemoves()
    {
        Stock stock = new() { Id = 3, Ticker = "ABC", CompanyName = "Alpha", LogoPath = "alpha.png" };
        Event activeEvent = new() { Id = 1, StockId = 3 };
        List<Stock> stocks = [stock];
        List<Event> events = [activeEvent];
        Mock<IStockRepository> stockRepo = new();
        Mock<IEventRepository> eventRepo = new();
        stockRepo.Setup(x => x.All()).Returns(() => stocks.Where(s => !s.IsDeleted).AsQueryable().BuildMock());
        stockRepo.Setup(x => x.AllWithDeleted()).Returns(() => stocks.AsQueryable().BuildMock());
        stockRepo.Setup(x => x.AllWithDeletedAsNoTracking()).Returns(() => stocks.AsQueryable().BuildMock());
        eventRepo.Setup(x => x.All()).Returns(() => events.Where(e => !e.IsDeleted).AsQueryable().BuildMock());
        eventRepo.Setup(x => x.AllWithDeleted()).Returns(() => events.AsQueryable().BuildMock());
        stockRepo.Setup(x => x.SoftDelete(stock)).Callback(() => stock.IsDeleted = true);
        eventRepo.Setup(x => x.SoftDelete(activeEvent)).Callback(() => activeEvent.IsDeleted = true);
        stockRepo.Setup(x => x.Recover(stock)).Callback(() => stock.IsDeleted = false);
        eventRepo.Setup(x => x.Recover(activeEvent)).Callback(() => activeEvent.IsDeleted = false);
        stockRepo.Setup(x => x.Remove(stock)).Callback(() => stocks.Remove(stock));
        stockRepo.Setup(x => x.SaveChangesAsync()).ReturnsAsync(1);
        AdministratorService service = new(CreateUserManager([]).Object, CreateRoleManager([]).Object, stockRepo.Object,
            eventRepo.Object, Mock.Of<IPortfolioStockRepository>(), Mock.Of<ITransactionRepository>(),
            Mock.Of<ILearningRepository>(), new MemoryCache(new MemoryCacheOptions()));

        Assert.That((await service.GetAllAssets()).Single().Ticker, Is.EqualTo("ABC"));
        Assert.That(await service.DelistAssetAsync(3), Is.True);
        Assert.That(stock.IsDeleted && activeEvent.IsDeleted, Is.True);
        Assert.That(await service.ListAssetAsync(3), Is.True);
        Assert.That(stock.IsDeleted || activeEvent.IsDeleted, Is.False);
        Assert.That(await service.DeleteAssetAsync("ABC"), Is.True);
        Assert.That(stocks, Is.Empty);
        Assert.That(await service.DelistAssetAsync(99), Is.False);
        Assert.That(await service.ListAssetAsync(99), Is.False);
        Assert.That(await service.DeleteAssetAsync("MISSING"), Is.False);
    }
}