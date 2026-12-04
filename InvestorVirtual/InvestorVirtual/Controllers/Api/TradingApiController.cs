namespace InvestorVirtual.Web.Controllers.Api;

using System.Security.Claims;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

using InvestorVirtual.Services.Core.Contracts;
using InvestorVirtual.Web.ViewModels.Investment;
using InvestorVirtual.Services.Core.Data.Investment.Request;
using InvestorVirtual.Services.Core.Data.Investment.Response;

[Authorize]
[Route("api/trading")]
[ApiController]
public class TradingApiController(IInvestmentService investmentService) : ControllerBase
{
    [HttpPost("buy")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BuyStock([FromBody] BuyStockInputModel inputModel)
    {
        /* [ApiController] automatically validates [FromBody] model binding and DataAnnotations
        and returns 400 Bad Request before this action executes, so an explicit ModelState check isn't needed here. */

        // Gets the user ID and runs several checks to ensure the user is logged in and has a portfolio before proceeding with the buy operation
        string? userId = GetUserId();

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new { message = "You must be logged in." });
        }

        bool portfolioExists = await investmentService.PortfolioExistsAsync(userId);

        if (!portfolioExists)
        {
            return BadRequest(new { message = "Portfolio does not exist." });
        }

        if (inputModel.Quantity == 0m)
        {
            return BadRequest(new TradeResultResponseModel
            {
                Success = false,
                Message = "Order quantity cannot be zero."
            });
        }

        // Maps the input model to a request model and calls the investment service to execute the buy operation
        BuyStockRequestModel request = new BuyStockRequestModel
        {
            UserId = userId,
            Ticker = inputModel.Ticker,
            Quantity = inputModel.Quantity
        };

        // Gets the result response from the investment service and returns an appropriate HTTP response based on the success or failure of the buy operation
        TradeResultResponseModel result = await investmentService.BuyStockAsync(request);

        if (!result.Success)
        {
            return BadRequest(new { message = result.ErrorMessage ?? "Buy order could not be completed." });
        }

        return Ok(new { message = result.Message ?? "Buy order executed." });
    }

    [HttpPost("sell")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SellStock([FromBody] SellStockInputModel inputModel)
    {
        /* [ApiController] automatically validates [FromBody] model binding and DataAnnotations
        and returns 400 Bad Request before this action executes, so an explicit ModelState check isn't needed here. */

        // Gets the user ID and runs several checks to ensure the user is logged in and has a portfolio before proceeding with the buy operation
        string? userId = GetUserId();

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new { message = "You must be logged in." });
        }

        bool portfolioExists = await investmentService.PortfolioExistsAsync(userId);

        if (!portfolioExists)
        {
            return BadRequest(new { message = "Portfolio does not exist." });
        }

        if (inputModel.Quantity == 0m)
        {
            return BadRequest(new TradeResultResponseModel
            {
                Success = false,
                Message = "Order quantity cannot be zero."
            });
        }

        // Maps the input model to a request model and calls the investment service to execute the buy operation
        SellStockRequestModel request = new SellStockRequestModel
        {
            UserId = userId,
            Ticker = inputModel.Ticker,
            Quantity = inputModel.Quantity
        };

        // Gets the result response from the investment service and returns an appropriate HTTP response based on the success or failure of the buy operation
        TradeResultResponseModel result = await investmentService.SellStockAsync(request);

        if (!result.Success)
        {
            return BadRequest(new { message = result.ErrorMessage ?? "Sell order could not be completed." });
        }

        return Ok(new { message = result.Message ?? "Sell order executed." });
    }

    private string? GetUserId() => User?.FindFirstValue(ClaimTypes.NameIdentifier);
}