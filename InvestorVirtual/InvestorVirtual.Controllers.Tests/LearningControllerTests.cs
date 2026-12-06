namespace InvestorVirtual.Controllers.Tests;

using InvestorVirtual.Data.Models.Enums;
using InvestorVirtual.Services.Core.Contracts;
using InvestorVirtual.Services.Core.Data.Learning.Request;
using InvestorVirtual.Services.Core.Data.Learning.Response;
using InvestorVirtual.Web.Controllers;
using InvestorVirtual.Web.ViewModels.Learning;
using Microsoft.AspNetCore.Mvc;
using Moq;

public class LearningControllerTests
{
    private static AllLearningTermCategoriesModel[] Categories() =>
    [new() { Id = (int)TermCategory.General, Name = "General" }, new() { Id = (int)TermCategory.ChartPattern, Name = "Chart Pattern" }];

    private static LearningTermInputModel ValidInput() => new()
    {
        TermName = "Example", Slug = "example", Description = "Example description", CategoryId = (int)TermCategory.General
    };

    private static LearningServiceModel Existing() => new()
    {
        Id = 7, Slug = "existing", TermName = "Existing", Description = "Existing description", Category = TermCategory.General
    };

    private static LearningController CreateController(Mock<ILearningService> learning, Mock<ITermCategoryService> categories)
    {
        LearningController controller = new(learning.Object, categories.Object);
        ControllerTestHelpers.SetUser(controller, "user");
        return controller;
    }

    [TestCase(0, 1, 25, 3)]
    [TestCase(99, 3, 25, 3)]
    [TestCase(2, 2, 0, 0)]
    public async Task Index_ClampsPageAndSetsPagingData(int requestedPage, int expectedPage, int total, int pages)
    {
        Mock<ILearningService> learning = new();
        Mock<ITermCategoryService> categories = new();
        learning.Setup(x => x.GetTotalLearningTermsCountAsync()).ReturnsAsync(total);
        learning.Setup(x => x.GetAllLearningTermsAsync(It.IsAny<int>())).ReturnsAsync(Array.Empty<LearningServiceModel>());
        LearningController controller = CreateController(learning, categories);

        ViewResult result = (ViewResult)await controller.Index(requestedPage);

        Assert.That(controller.ViewBag.TotalPages, Is.EqualTo(pages));
        Assert.That(controller.ViewBag.CurrentPage, Is.EqualTo(expectedPage));
        Assert.That(result.Model, Is.Not.Null);
        learning.Verify(x => x.GetAllLearningTermsAsync(expectedPage), total > 0 ? Times.Once() : Times.Never());
    }

    [Test]
    public async Task CreateGet_ReturnsModelWithCategories()
    {
        Mock<ILearningService> learning = new();
        Mock<ITermCategoryService> categories = new();
        categories.Setup(x => x.GetAllCategories()).Returns(Categories());
        LearningController controller = CreateController(learning, categories);

        ViewResult result = (ViewResult)controller.Create();

        Assert.That(((LearningTermInputModel)result.Model!).Categories.Select(x => x.Name), Is.EqualTo(new[] { "General", "Chart Pattern" }));
    }

    [Test]
    public async Task CreatePost_RejectsInvalidModelCategoryAndDuplicate()
    {
        Mock<ILearningService> learning = new();
        Mock<ITermCategoryService> categories = new();
        categories.Setup(x => x.GetAllCategories()).Returns(Categories());
        LearningController controller = CreateController(learning, categories);
        LearningTermInputModel model = ValidInput();

        controller.ModelState.AddModelError("TermName", "Invalid");
        ViewResult invalid = (ViewResult)await controller.Create(model);
        Assert.That(invalid.Model, Is.SameAs(model));
        Assert.That(controller.ModelState[string.Empty]!.Errors.Single().ErrorMessage, Is.EqualTo("Invalid data was detected! Please try again!"));
        Assert.That(model.Categories.Count(), Is.EqualTo(2));
        controller.ModelState.Clear();

        model.CategoryId = 99;
        ViewResult badCategory = (ViewResult)await controller.Create(model);
        Assert.That(controller.ModelState[nameof(model.CategoryId)]!.Errors.Single().ErrorMessage, Is.EqualTo("Please select a valid category."));
        Assert.That(model.Categories.Count(), Is.EqualTo(2));
        controller.ModelState.Clear();

        model.CategoryId = (int)TermCategory.General;
        learning.Setup(x => x.LearningTermExistsAsync("Example", "example")).ReturnsAsync(true);
        ViewResult duplicate = (ViewResult)await controller.Create(model);
        Assert.That(controller.ModelState[string.Empty]!.Errors.Single().ErrorMessage, Is.EqualTo("A learning term with this name or slug already exists."));
        Assert.That(model.Categories.Count(), Is.EqualTo(2));
        learning.Verify(x => x.AddLearningTermAsync(It.IsAny<LearningTermRequestModel>()), Times.Never);
    }

    [Test]
    public async Task CreatePost_MapsRequestAndHandlesServiceException()
    {
        Mock<ILearningService> learning = new();
        Mock<ITermCategoryService> categories = new();
        categories.Setup(x => x.GetAllCategories()).Returns(Categories());
        LearningTermRequestModel? captured = null;
        learning.Setup(x => x.LearningTermExistsAsync("Example", "example")).ReturnsAsync(false);
        learning.Setup(x => x.AddLearningTermAsync(It.IsAny<LearningTermRequestModel>()))
            .Callback<LearningTermRequestModel>(request => captured = request).Returns(Task.CompletedTask);
        LearningController controller = CreateController(learning, categories);

        RedirectToActionResult result = (RedirectToActionResult)await controller.Create(ValidInput());
        Assert.That(result.ActionName, Is.EqualTo("Index"));
        Assert.That(controller.TempData["SuccessMessage"], Is.EqualTo("Successfully added new learning term!"));
        Assert.That(captured?.TermName, Is.EqualTo("Example"));
        Assert.That(captured?.Slug, Is.EqualTo("example"));
        Assert.That(captured?.CategoryId, Is.EqualTo((int)TermCategory.General));

        learning.Setup(x => x.AddLearningTermAsync(It.IsAny<LearningTermRequestModel>())).ThrowsAsync(new InvalidOperationException());
        controller.ModelState.Clear();
        ViewResult failed = (ViewResult)await controller.Create(ValidInput());
        Assert.That(failed.Model, Is.TypeOf<LearningTermInputModel>());
        Assert.That(controller.TempData["ErrorMessage"], Does.Contain("unexpected error"));
        Assert.That(((LearningTermInputModel)failed.Model!).Categories.Count(), Is.EqualTo(2));
    }

    [Test]
    public async Task EditGetAndPost_ValidatePairAndMapChanges()
    {
        Mock<ILearningService> learning = new();
        Mock<ITermCategoryService> categories = new();
        categories.Setup(x => x.GetAllCategories()).Returns(Categories());
        learning.Setup(x => x.GetLearningTermAsync(7, "existing")).ReturnsAsync(Existing());
        learning.Setup(x => x.LearningTermExistsForEditAsync(7, "Example", "example")).ReturnsAsync(false);
        learning.Setup(x => x.EditLearningTermAsync(7, "existing", It.IsAny<LearningTermRequestModel>())).Returns(Task.CompletedTask);
        LearningController controller = CreateController(learning, categories);

        ViewResult editView = (ViewResult)await controller.Edit(7, "existing");
        Assert.That(((LearningTermInputModel)editView.Model!).TermName, Is.EqualTo("Existing"));
        Assert.That(await controller.Edit(8, "wrong"), Is.TypeOf<NotFoundResult>());

        RedirectToActionResult result = (RedirectToActionResult)await controller.Edit(7, "existing", ValidInput());
        Assert.That(result.ActionName, Is.EqualTo("Index"));
        Assert.That(controller.TempData["SuccessMessage"], Is.EqualTo("Successfully edited the learning term!"));
        learning.Verify(x => x.EditLearningTermAsync(7, "existing", It.Is<LearningTermRequestModel>(m => m.TermName == "Example" && m.Slug == "example")), Times.Once);
    }

    [Test]
    public async Task EditPost_RejectsTamperingValidationDuplicateAndHandlesException()
    {
        Mock<ILearningService> learning = new();
        Mock<ITermCategoryService> categories = new();
        categories.Setup(x => x.GetAllCategories()).Returns(Categories());
        LearningController controller = CreateController(learning, categories);
        RedirectToActionResult tampered = (RedirectToActionResult)await controller.Edit(1, "bad", ValidInput());
        Assert.That(tampered.ActionName, Is.EqualTo("Index"));
        Assert.That(controller.TempData["ErrorMessage"], Is.EqualTo("Security validation failed! Editing aborted!"));
        learning.Verify(x => x.EditLearningTermAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<LearningTermRequestModel>()), Times.Never);

        learning.Setup(x => x.GetLearningTermAsync(7, "existing")).ReturnsAsync(Existing());
        LearningTermInputModel model = ValidInput();
        controller.ModelState.AddModelError("Slug", "Invalid");
        ViewResult invalid = (ViewResult)await controller.Edit(7, "existing", model);
        Assert.That(model.Categories.Count(), Is.EqualTo(2));
        controller.ModelState.Clear();
        learning.Setup(x => x.LearningTermExistsForEditAsync(7, "Example", "example")).ReturnsAsync(true);
        ViewResult duplicate = (ViewResult)await controller.Edit(7, "existing", model);
        Assert.That(controller.ModelState[string.Empty]!.Errors.Single().ErrorMessage, Is.EqualTo("A learning term with this name or slug already exists."));
        controller.ModelState.Clear();
        learning.Setup(x => x.LearningTermExistsForEditAsync(7, "Example", "example")).ReturnsAsync(false);
        learning.Setup(x => x.EditLearningTermAsync(7, "existing", It.IsAny<LearningTermRequestModel>())).ThrowsAsync(new InvalidOperationException());
        ViewResult failed = (ViewResult)await controller.Edit(7, "existing", model);
        Assert.That(controller.TempData["ErrorMessage"], Does.Contain("unexpected error"));
        Assert.That(((LearningTermInputModel)failed.Model!).Categories.Count(), Is.EqualTo(2));
    }

    [Test]
    public async Task DeleteActions_RequireMatchingIdAndSlugAndReportOutcome()
    {
        Mock<ILearningService> learning = new();
        Mock<ITermCategoryService> categories = new();
        learning.Setup(x => x.GetLearningTermAsync(7, "existing")).ReturnsAsync(Existing());
        learning.Setup(x => x.DeleteLearningTermAsync(7)).Returns(Task.CompletedTask);
        LearningController controller = CreateController(learning, categories);

        Assert.That(await controller.Delete(8, "wrong"), Is.TypeOf<NotFoundResult>());
        ViewResult view = (ViewResult)await controller.Delete(7, "existing");
        Assert.That(((LearningServiceModel)view.Model!).Id, Is.EqualTo(7));
        RedirectToActionResult deleted = (RedirectToActionResult)await controller.DeleteConfirmed(7, "existing");
        Assert.That(deleted.ActionName, Is.EqualTo("Index"));
        Assert.That(controller.TempData["SuccessMessage"], Is.EqualTo("Learning term successfully deleted!"));
        learning.Verify(x => x.DeleteLearningTermAsync(7), Times.Once);

        RedirectToActionResult tampered = (RedirectToActionResult)await controller.DeleteConfirmed(7, "wrong");
        Assert.That(tampered.ActionName, Is.EqualTo("Index"));
        Assert.That(controller.TempData["ErrorMessage"], Is.EqualTo("Security validation failed! Deletion aborted!"));
        learning.Setup(x => x.DeleteLearningTermAsync(7)).ThrowsAsync(new InvalidOperationException());
        RedirectToActionResult failure = (RedirectToActionResult)await controller.DeleteConfirmed(7, "existing");
        Assert.That(failure.ActionName, Is.EqualTo("Index"));
        Assert.That(controller.TempData["ErrorMessage"], Is.EqualTo("An error occurred while trying to delete the term."));
    }
}