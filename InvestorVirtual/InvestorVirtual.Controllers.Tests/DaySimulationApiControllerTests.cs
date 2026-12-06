namespace InvestorVirtual.Controllers.Tests;

using InvestorVirtual.Services.Core.Contracts;
using InvestorVirtual.Web.Controllers.Api;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

public class DaySimulationApiControllerTests
{
    [Test]
    public async Task AdvanceDay_RejectsMissingUserAndCurrentDayAtMaximum()
    {
        Mock<IInvestmentService> service = new();
        DaySimulationApiController controller = new(service.Object, NullLogger<DaySimulationApiController>.Instance);
        ControllerTestHelpers.SetUser(controller, null);
        UnauthorizedObjectResult unauthorized = (UnauthorizedObjectResult)await controller.AdvanceDay();
        Assert.That(ControllerTestHelpers.GetProperty<string>(unauthorized.Value!, "message"), Is.EqualTo("You must be logged in."));
        service.Verify(x => x.GetSimulationStatusAsync(It.IsAny<string>()), Times.Never);

        ControllerTestHelpers.SetUser(controller, "user");
        service.Setup(x => x.GetSimulationStatusAsync("user")).ReturnsAsync(10);
        BadRequestObjectResult atMax = (BadRequestObjectResult)await controller.AdvanceDay();
        Assert.That(ControllerTestHelpers.GetProperty<string>(atMax.Value!, "message"), Is.EqualTo("Simulation is already at Day 10!"));
        Assert.That(ControllerTestHelpers.GetProperty<int>(atMax.Value!, "currentDay"), Is.EqualTo(10));
        Assert.That(ControllerTestHelpers.GetProperty<bool>(atMax.Value!, "isAtMaxDay"), Is.True);
        service.Verify(x => x.AdvanceDayAsync(It.IsAny<string>()), Times.Never);
    }

    [TestCase(3, 4, "Advanced to Day 4 of 10.", false)]
    [TestCase(9, 10, "You have reached Day 10! Simulation complete.", true)]
    public async Task AdvanceDay_AdvancesAndReturnsDayDetails(int previousDay, int newDay, string message, bool atMax)
    {
        Mock<IInvestmentService> service = new();
        service.Setup(x => x.GetSimulationStatusAsync("user")).ReturnsAsync(previousDay);
        service.Setup(x => x.AdvanceDayAsync("user")).ReturnsAsync(newDay);
        DaySimulationApiController controller = new(service.Object, NullLogger<DaySimulationApiController>.Instance);
        ControllerTestHelpers.SetUser(controller, "user");

        OkObjectResult result = (OkObjectResult)await controller.AdvanceDay();

        Assert.That(ControllerTestHelpers.GetProperty<string>(result.Value!, "message"), Is.EqualTo(message));
        Assert.That(ControllerTestHelpers.GetProperty<int>(result.Value!, "previousDay"), Is.EqualTo(previousDay));
        Assert.That(ControllerTestHelpers.GetProperty<int>(result.Value!, "currentDay"), Is.EqualTo(newDay));
        Assert.That(ControllerTestHelpers.GetProperty<bool>(result.Value!, "isAtMaxDay"), Is.EqualTo(atMax));
        service.Verify(x => x.AdvanceDayAsync("user"), Times.Once);
    }

    [Test]
    public async Task ResetSimulation_RejectsMissingUserAndMissingPortfolio()
    {
        Mock<IInvestmentService> service = new();
        DaySimulationApiController controller = new(service.Object, NullLogger<DaySimulationApiController>.Instance);
        ControllerTestHelpers.SetUser(controller, null);
        Assert.That(await controller.ResetSimulation(), Is.TypeOf<UnauthorizedObjectResult>());
        service.Verify(x => x.PortfolioExistsAsync(It.IsAny<string>()), Times.Never);

        ControllerTestHelpers.SetUser(controller, "user");
        service.Setup(x => x.PortfolioExistsAsync("user")).ReturnsAsync(false);
        NotFoundObjectResult notFound = (NotFoundObjectResult)await controller.ResetSimulation();
        Assert.That(ControllerTestHelpers.GetProperty<string>(notFound.Value!, "message"), Is.EqualTo("Portfolio was not found for this account."));
        service.Verify(x => x.ResetSimulationAsync(It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task ResetSimulation_ReturnsSuccessAndHandlesException()
    {
        Mock<IInvestmentService> service = new();
        service.Setup(x => x.PortfolioExistsAsync("user")).ReturnsAsync(true);
        service.Setup(x => x.ResetSimulationAsync("user")).Returns(Task.CompletedTask);
        DaySimulationApiController controller = new(service.Object, NullLogger<DaySimulationApiController>.Instance);
        ControllerTestHelpers.SetUser(controller, "user");

        OkObjectResult success = (OkObjectResult)await controller.ResetSimulation();
        Assert.That(ControllerTestHelpers.GetProperty<string>(success.Value!, "message"), Is.EqualTo("Simulation has been reset to Day 1."));
        Assert.That(ControllerTestHelpers.GetProperty<int>(success.Value!, "currentDay"), Is.EqualTo(1));

        service.Setup(x => x.ResetSimulationAsync("user")).ThrowsAsync(new InvalidOperationException("failed"));
        ObjectResult failure = (ObjectResult)await controller.ResetSimulation();
        Assert.That(failure.StatusCode, Is.EqualTo(500));
        Assert.That(ControllerTestHelpers.GetProperty<string>(failure.Value!, "message"), Is.EqualTo("Something went wrong while resetting the simulation! Please try again."));
    }

    [Test]
    public void Endpoints_RequireAuthorizationAndExposePostRoutes()
    {
        Assert.That(typeof(DaySimulationApiController).GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), true), Is.Not.Empty);
        Assert.That(typeof(DaySimulationApiController).GetCustomAttributes(typeof(RouteAttribute), true)
            .Cast<RouteAttribute>().Single().Template, Is.EqualTo("api/day-simulation"));
        foreach (string actionName in new[] { nameof(DaySimulationApiController.AdvanceDay), nameof(DaySimulationApiController.ResetSimulation) })
        {
            var method = typeof(DaySimulationApiController).GetMethod(actionName)!;
            Assert.That(method.GetCustomAttributes(typeof(HttpPostAttribute), true), Is.Not.Empty);
        }
    }
}
