namespace InvestorVirtual.Controllers.Tests;

using InvestorVirtual.Services.Core.Contracts;
using InvestorVirtual.Services.Core.Data.Administrator.Response;
using InvestorVirtual.Web.Areas.Administrator.Controllers;
using InvestorVirtual.Web.Areas.Administrator.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Moq;

public class DashboardControllerTests
{
    [Test]
    public void Index_MapsAnalyticsToViewModel()
    {
        Mock<IAdministratorService> service = new();
        service.Setup(x => x.GetAnalyticsAsync()).Returns(new AnalyticsResponseModel
        {
            TotalUsers = 2, TotalAssets = 3, TotalInvestments = 4,
            TotalTransactions = 5, TotalLearningTerms = 6
        });
        DashboardController controller = new(service.Object);

        ViewResult result = (ViewResult)controller.Index();
        AnalyticsViewModel model = (AnalyticsViewModel)result.Model!;

        Assert.Multiple(() =>
        {
            Assert.That(model.TotalUsers, Is.EqualTo(2));
            Assert.That(model.TotalAssets, Is.EqualTo(3));
            Assert.That(model.TotalInvestments, Is.EqualTo(4));
            Assert.That(model.TotalTransactions, Is.EqualTo(5));
            Assert.That(model.TotalLearningTerms, Is.EqualTo(6));
        });
        service.Verify(x => x.GetAnalyticsAsync(), Times.Once);
    }

    [Test]
    public void Controller_RequiresAdministratorAreaAndRole()
    {
        Assert.That(typeof(DashboardController).GetCustomAttributes(typeof(Microsoft.AspNetCore.Mvc.AreaAttribute), true)
            .Cast<Microsoft.AspNetCore.Mvc.AreaAttribute>().Single().RouteValue, Is.EqualTo("Administrator"));
        Assert.That(typeof(DashboardController).BaseType!.GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), true)
            .Cast<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>().Single().Roles, Is.EqualTo("Administrator"));
    }
}