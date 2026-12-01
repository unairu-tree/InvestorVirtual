namespace InvestorVirtual.Web.Controllers.Api;

using System.Security.Claims;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

using InvestorVirtual.Services.Core.Contracts;

using static InvestorVirtual.GCommon.ApplicationConstants;

[Authorize]
[Route("api/day-simulation")]
[ApiController]
public class DaySimulationApiController(IInvestmentService investmentService, IDaySimulationService simulationService, ILogger<DaySimulationApiController> logger) : ControllerBase
{
    [HttpPost("advance-day")]
    public async Task<IActionResult> AdvanceDay()
    {
        // Gets user ID and checks if the user is authorized to perform the action
        string? userId = GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new { message = "You must be logged in." });
        }

        // Gets the current day from the simulation
        int currentDay = (await simulationService.GetSimulationStatusAsync()).Day;

        // If the day is equal to or higher than 10 notifies the user that they are on the last day of simulation
        if (currentDay >= MaxSimulationDays)
        {
            return BadRequest(new
            {
                message = $"Simulation is already at Day {MaxSimulationDays}!",
                currentDay,
                isAtMaxDay = true
            });
        }

        // Otherwise it advances the day and gets the new value
        int newDay = await simulationService.AdvanceDayAsync();

        string message = newDay == MaxSimulationDays
            ? $"You have reached Day {MaxSimulationDays}! Simulation complete."
            : $"Advanced to Day {newDay} of {MaxSimulationDays}.";

        return Ok(new
        {
            message,
            previousDay = currentDay,
            currentDay = newDay,
            isAtMaxDay = newDay >= MaxSimulationDays
        });
    }

    [HttpPost("reset")]
    public async Task<IActionResult> ResetSimulation() // Accept no outside parameters to avoid parameter tampering
    {
        string? userId = GetUserId(); // Uses base controller method to get the user ID

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new { message = "You must be logged in." }); // Put in place to prevent unauthorized users from resetting the simulation, even though the front end should prevent this
        }
            

        if (!await investmentService.PortfolioExistsAsync(userId)) // If by any chance they are able to send a false request I utilize the matching guids for user/portfolio and use the base controller's method-found user guid to check if a portfolio exits
        {
            return NotFound(new { message = "Portfolio was not found for this account." }); // If not I return 404
        } 

        try
        {
            // Resets simulation back to day 1
            await simulationService.ResetSimulationAsync(); // Days are seeded by default and method does not accept parameter as well, attacks shouldn't be able to break this

            // Resets the user's portfolio balance and clears their transactions
            await investmentService.ResetSimulationAsync(userId);

            return Ok(new
            {
                message = "Simulation has been reset to Day 1.", // Displays a message
                currentDay = 1
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while resetting the simulation for user {UserId}.", userId); // Logs the error with the user ID for debugging purposes
            return StatusCode(StatusCodes.Status500InternalServerError, new
            {
                message = "Something went wrong while resetting the simulation! Please try again."
            });
        }
    }

    private string? GetUserId() => User?.FindFirstValue(ClaimTypes.NameIdentifier);
}