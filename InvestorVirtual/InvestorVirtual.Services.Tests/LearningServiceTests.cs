namespace InvestorVirtual.Services.Tests;

using InvestorVirtual.Data.Models;
using InvestorVirtual.Data.Models.Enums;
using InvestorVirtual.Data.Repository.Contracts;
using InvestorVirtual.Services.Core;
using InvestorVirtual.Services.Core.Data.Learning.Request;
using Microsoft.Extensions.Logging;
using MockQueryable;
using MockQueryable.Moq;
using Moq;

public class LearningServiceTests
{
    private static LearningTerm Term(int id, string name, string slug, bool deleted = false) => new()
    {
        Id = id, TermName = name, Slug = slug, Description = $"{name} description",
        Category = TermCategory.General, IsDeleted = deleted
    };

    private static LearningTermRequestModel Request(string name = "New term", string slug = "new-term") => new()
    {
        TermName = name, Slug = slug, Description = "New description", CategoryId = (int)TermCategory.ChartPattern
    };

    [Test]
    public async Task GetAllLearningTermsAsync_SortsProjectsAndPaginatesTenPerPage()
    {
        List<LearningTerm> terms = Enumerable.Range(1, 13)
            .Select(i => Term(i, $"Term {14 - i:00}", $"term-{i}"))
            .ToList();
        Mock<ILearningRepository> repository = new();
        repository.Setup(r => r.AllAsNoTracking()).Returns(terms.AsQueryable().BuildMock());
        LearningService service = new(repository.Object, Mock.Of<ILogger<LearningService>>());

        var result = (await service.GetAllLearningTermsAsync(2)).ToArray();

        Assert.That(result, Has.Length.EqualTo(3));
        Assert.That(result.Select(x => x.TermName), Is.Ordered.Ascending);
        Assert.That(result.Select(x => x.Id), Is.EquivalentTo(new[] { 3, 2, 1 }));
        Assert.That(result.All(x => !string.IsNullOrEmpty(x.Slug) && !string.IsNullOrEmpty(x.Description)), Is.True);
    }

    [Test]
    public async Task GetLearningTermAsync_RequiresBothIdAndSlug()
    {
        List<LearningTerm> terms = [Term(1, "Alpha", "alpha")];
        Mock<ILearningRepository> repository = new();
        repository.Setup(r => r.AllAsNoTracking()).Returns(terms.AsQueryable().BuildMock());
        LearningService service = new(repository.Object, Mock.Of<ILogger<LearningService>>());

        var found = await service.GetLearningTermAsync(1, "alpha");
        var missing = await service.GetLearningTermAsync(1, "other");

        Assert.That(found?.TermName, Is.EqualTo("Alpha"));
        Assert.That(missing, Is.Null);
    }

    [Test]
    public async Task ExistenceChecks_UseNameSlugAndExcludeCurrentEditId()
    {
        List<LearningTerm> terms = [Term(1, "Alpha", "alpha"), Term(2, "Beta", "beta")];
        Mock<ILearningRepository> repository = new();
        repository.Setup(r => r.AllAsNoTracking()).Returns(terms.AsQueryable().BuildMock());
        LearningService service = new(repository.Object, Mock.Of<ILogger<LearningService>>());

        Assert.That(await service.LearningTermExistsAsync("Alpha", "alpha"), Is.True);
        Assert.That(await service.LearningTermExistsAsync("Alpha", "wrong"), Is.False);
        Assert.That(await service.LearningTermExistsForEditAsync(1, "Alpha", "alpha"), Is.False);
        Assert.That(await service.LearningTermExistsForEditAsync(1, "Beta", "other"), Is.True);
        Assert.That(await service.LearningTermExistsForEditAsync(2, "Alpha", "alpha"), Is.True);
        Assert.That(await service.LearningTermExistsForEditAsync(1, "Unique", "unique"), Is.False);
    }

    [Test]
    public async Task AddLearningTermAsync_AddsNewTermWithRequestedFields()
    {
        List<LearningTerm> terms = [];
        Mock<ILearningRepository> repository = new();
        repository.Setup(r => r.AllWithDeleted()).Returns(() => terms.AsQueryable().BuildMock());
        LearningTerm? added = null;
        repository.Setup(r => r.AddAsync(It.IsAny<LearningTerm>())).Callback<LearningTerm>(term => added = term).Returns(Task.CompletedTask);
        repository.Setup(r => r.SaveChangesAsync()).ReturnsAsync(1);
        LearningService service = new(repository.Object, Mock.Of<ILogger<LearningService>>());

        await service.AddLearningTermAsync(Request());

        Assert.That(added, Is.Not.Null);
        Assert.That(added!.TermName, Is.EqualTo("New term"));
        Assert.That(added.Slug, Is.EqualTo("new-term"));
        Assert.That(added.Description, Is.EqualTo("New description"));
        Assert.That(added.Category, Is.EqualTo(TermCategory.ChartPattern));
        repository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Test]
    public async Task AddLearningTermAsync_RecoversDeletedTermAndRejectsActiveDuplicate()
    {
        LearningTerm deleted = Term(1, "Old", "new-term", true);
        List<LearningTerm> terms = [deleted];
        Mock<ILearningRepository> repository = new();
        repository.Setup(r => r.AllWithDeleted()).Returns(() => terms.AsQueryable().BuildMock());
        repository.Setup(r => r.SaveChangesAsync()).ReturnsAsync(1);
        repository.Setup(r => r.Recover(It.IsAny<LearningTerm>())).Callback<LearningTerm>(term => term.IsDeleted = false);
        LearningService service = new(repository.Object, Mock.Of<ILogger<LearningService>>());

        await service.AddLearningTermAsync(Request());
        Assert.That(deleted.IsDeleted, Is.False);
        Assert.That(deleted.TermName, Is.EqualTo("New term"));
        Assert.That(deleted.Category, Is.EqualTo(TermCategory.ChartPattern));
        Assert.That(async () => await service.AddLearningTermAsync(Request()), Throws.TypeOf<InvalidOperationException>());
    }

    [Test]
    public async Task EditLearningTermAsync_UpdatesMatchingTermAndThrowsForMissingTerm()
    {
        LearningTerm term = Term(1, "Old", "old");
        List<LearningTerm> terms = [term];
        Mock<ILearningRepository> repository = new();
        repository.Setup(r => r.All()).Returns(() => terms.Where(x => !x.IsDeleted).AsQueryable().BuildMock());
        repository.Setup(r => r.SaveChangesAsync()).ReturnsAsync(1);
        LearningService service = new(repository.Object, Mock.Of<ILogger<LearningService>>());

        await service.EditLearningTermAsync(1, "old", Request());

        Assert.That(term.TermName, Is.EqualTo("New term"));
        Assert.That(term.Slug, Is.EqualTo("new-term"));
        Assert.That(term.Description, Is.EqualTo("New description"));
        Assert.That(term.Category, Is.EqualTo(TermCategory.ChartPattern));
        Assert.That(async () => await service.EditLearningTermAsync(1, "wrong", Request()), Throws.TypeOf<InvalidOperationException>());
    }

    [Test]
    public async Task DeleteAndCount_OnlyIncludeActiveTerms()
    {
        LearningTerm active = Term(1, "Active", "active");
        LearningTerm deleted = Term(2, "Deleted", "deleted", true);
        List<LearningTerm> terms = [active, deleted];
        Mock<ILearningRepository> repository = new();
        repository.Setup(r => r.All()).Returns(() => terms.Where(x => !x.IsDeleted).AsQueryable().BuildMock());
        repository.Setup(r => r.AllAsNoTracking()).Returns(() => terms.Where(x => !x.IsDeleted).AsQueryable().BuildMock());
        repository.Setup(r => r.SoftDelete(active)).Callback(() => active.IsDeleted = true);
        repository.Setup(r => r.SaveChangesAsync()).ReturnsAsync(1);
        LearningService service = new(repository.Object, Mock.Of<ILogger<LearningService>>());

        Assert.That(await service.GetTotalLearningTermsCountAsync(), Is.EqualTo(1));
        await service.DeleteLearningTermAsync(1);
        Assert.That(active.IsDeleted, Is.True);
        await service.DeleteLearningTermAsync(99);
        repository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }
}