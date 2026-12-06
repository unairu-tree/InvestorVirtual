namespace InvestorVirtual.Services.Tests;

using InvestorVirtual.Data.Models.Enums;
using InvestorVirtual.Services.Core;
using InvestorVirtual.GCommon.Extensions;
using MockQueryable.Moq;

public class TermCategoryServiceTests
{
    [Test]
    public void GetAllCategories_ReturnsEveryEnumValueWithIdAndDisplayName()
    {
        TermCategoryService service = new();

        var result = service.GetAllCategories().ToArray();

        Assert.That(result, Has.Length.EqualTo(Enum.GetValues<TermCategory>().Length));
        foreach (TermCategory category in Enum.GetValues<TermCategory>())
        {
            var actual = result.Single(x => x.Id == (int)category);
            Assert.That(actual.Name, Is.EqualTo(category.GetDisplayName()));
        }
    }
}

internal static class TestQueryableExtensions
{
    public static IQueryable<TEntity> BuildMock<TEntity>(this IQueryable<TEntity> query)
        where TEntity : class => query.ToList().BuildMockDbSet().Object;
}