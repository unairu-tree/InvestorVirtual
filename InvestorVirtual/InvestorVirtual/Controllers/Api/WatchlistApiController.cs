namespace InvestorVirtual.Web.Controllers.Api;

using System.Security.Claims;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

using InvestorVirtual.Services.Core.Contracts;

[Authorize]
[Route("api/watchlist")]
[ApiController]
public class WatchlistApiController(IInvestmentService investmentService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> ToggleWatchlist([FromQuery] string ticker)
    {
        string? userId = GetUserId();

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new { message = "You must be logged in." });
        }

        if (string.IsNullOrEmpty(ticker))
        {
            return BadRequest(new { message = "Invalid ticker symbol." });
        }

        ticker = ticker.Trim().ToUpper(); // Normalize the ticker to uppercase for consistency

        // Fetches the portfolio GUID for the user, creating one if it doesn't exist
        string portfolioGuid = await investmentService.GetOrCreatePortfolioGuidAsync(userId);

        // Toggles the watchlist status for the asset and returns whether it was added or removed
        bool isBookmarked = await investmentService.ToggleWatchlistAsync(portfolioGuid, ticker);

        // Dynamically sets the TempData message based on whether the asset was added or removed from the watchlist
        string message = isBookmarked
            ? $"{ticker} added to your Watchlist!"
            : $"{ticker} removed from your Watchlist.";

        return Ok(new { ticker, isBookmarked, message });
    }

    private string? GetUserId() => User?.FindFirstValue(ClaimTypes.NameIdentifier);
}