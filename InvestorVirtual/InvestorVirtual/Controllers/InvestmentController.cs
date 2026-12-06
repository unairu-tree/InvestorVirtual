namespace InvestorVirtual.Web.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using InvestorVirtual.Web.ViewModels.Investment;

using InvestorVirtual.Services.Core.Contracts;
using InvestorVirtual.Services.Core.Data.Investment.Response;

public class InvestmentController(
    IInvestmentService investmentService,
    ILogger<InvestmentController> logger
    ) : BaseController
{
    [HttpGet]
    public async Task<IActionResult> Index(string? searchQuery, string? sector, string? sorting)
    {
        string? userId = GetUserId();

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(); // If the user is not logged in, return a unauthorized (this should never happen due to the [Authorize] attribute on the base controller)
        }

        int currentDay = await investmentService.GetSimulationStatusAsync(userId);

        IQueryable<AssetsResponseModel> allAssets = investmentService.GetAllAssets(searchQuery, sector);

        // Separate sorting check for performance
        if (sorting == "PerformanceAsc" || sorting == "PerformanceDesc")
        {
            // Materializes the query into a list
            List<AssetsResponseModel> filteredAssets = await allAssets.ToListAsync();

            // Pulls in the performance for the group of assets
            Dictionary<int, decimal> performances = await investmentService.GetAssetsPerformanceAsync(currentDay, filteredAssets.Select(a => a.Id));

            // Sorts the group of assets based on the users choice for performance ascending or descending
            IEnumerable<AssetsResponseModel> sortedByPerformance = sorting == "PerformanceAsc"
                ? filteredAssets.OrderBy(a => performances.GetValueOrDefault(a.Id, 0m)).ThenBy(a => a.Id)
                : filteredAssets.OrderByDescending(a => performances.GetValueOrDefault(a.Id, 0m)).ThenBy(a => a.Id);

            // Projects to the ViewModel and returns to the view.
            IEnumerable<AssetsViewModel> performanceViewModel = sortedByPerformance
                .Select(a => new AssetsViewModel
                {
                    Ticker = a.Ticker,
                    CompanyName = a.CompanyName,
                    Sector = a.Sector,
                    LogoPath = a.LogoPath,
                    PerformancePercent = performances.GetValueOrDefault(a.Id, 0m)
                })
                .ToArray();

            return View(performanceViewModel);
        }

        allAssets = sorting switch // More compact vesion of switch case to attach the kind of sorting the user desires to see
        {
            "AddedDesc" => allAssets.OrderByDescending(s => s.Id), // Since ID is auto-incremented (in our case I manually added ids for most entities to make sure EF core could seed them properly based on how their relations work) we can use the ID as a form of "when was it added"
            "AlphabeticalAsc" => allAssets.OrderBy(s => s.CompanyName), // Alphabetic ascending
            "AlphabeticalDesc" => allAssets.OrderByDescending(s => s.CompanyName), // Alphabetic descending
            _ => allAssets.OrderBy(s => s.Id) // Default: Added(id) ascending
        };

        // Materializes the query again and pulls out performance even when ordering by any other means
        List<AssetsResponseModel> orderedAssets = await allAssets.ToListAsync();
        Dictionary<int, decimal> standardPerformances = await investmentService.GetAssetsPerformanceAsync(
            currentDay,
            orderedAssets.Select(a => a.Id));

        IEnumerable<AssetsViewModel> assetsViewModel = await allAssets
            .Select(a => new AssetsViewModel
            {
                Ticker = a.Ticker,
                CompanyName = a.CompanyName,
                Sector = a.Sector,
                LogoPath = a.LogoPath,
                PerformancePercent = standardPerformances.GetValueOrDefault(a.Id, 0m)
            })
            .ToArrayAsync();

        return View(assetsViewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Details(string ticker)
    {
        string? userId = GetUserId();

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(); // If the user is not logged in, return a unauthorized (this should never happen due to the [Authorize] attribute on the base controller)
        }

        AssetsResponseModel? asset = await investmentService.GetAssetAsync(ticker);

        if (asset == null) // Potentially add a user ID check, but the [Authorize] on the base controller that this controlelr inherits from guarantees me that the user cannot reach details without logging in or registering first
        {
            return NotFound();
        }

        int currentDay = await investmentService.GetSimulationStatusAsync(userId);

        // This if check seeis if the day is 0, which means there is no portfolio created yet. Reasons for it being implemented like this is so we can fill the IEnumerable below once, instead of filling it twice depending on whether the portfolio exists or not
        if (currentDay == 0)
        {
            currentDay = 1;
        }

        IEnumerable<EventResponseModel> events = await investmentService.GetAllEventsAsync(asset.Id , currentDay);

        // Normally at this point I have confirmed that there is an actual asset and the day is seeded to start at 1, but I left this check here just in case
        if (!events.Any()) // .Any() instead of null, because the service method is returning a list that if the query goes wrong will return an empty list instead of a null
        {
            return NotFound();
        }

        DetailsViewModel detailsViewModel = new();
        bool portfolioExists = await investmentService.PortfolioExistsAsync(userId!);

        if (!portfolioExists)
        {
            detailsViewModel = new()
            {
                Id = asset.Id,
                Ticker = asset.Ticker,
                CompanyName = asset.CompanyName,
                ShortDescription = asset.ShortDescription,
                Sector = asset.Sector,
                LogoPath = asset.LogoPath,

                IsBullishVolume = await investmentService.IsBullishVolumeAsync(ticker, currentDay),
                PerformancePercent = await investmentService.GetAssetPerformanceAsync(ticker, currentDay),

                Events = events,

                PortfolioExists = false // If the portfolio does not exist, set this to false so the view can handle it accordingly
            };

            return View(detailsViewModel);
        }

        HoldingsResponseModel holdings = await investmentService.GetHoldingsAsync(userId!, ticker);

        detailsViewModel = new()
        {
            Id = asset.Id,
            Ticker = asset.Ticker,
            CompanyName = asset.CompanyName,
            ShortDescription = asset.ShortDescription,
            Sector = asset.Sector,
            LogoPath = asset.LogoPath,

            IsBullishVolume = await investmentService.IsBullishVolumeAsync(ticker, currentDay),
            PerformancePercent = await investmentService.GetAssetPerformanceAsync(ticker, currentDay),

            IsInWatchlist = await investmentService.IsInWatchlistAsync(userId!, ticker),

            Events = events,

            AvailableCash = holdings.AvailableCash,
            OwnedShares = holdings.OwnedShares,

            PortfolioExists = true // If the portfolio exists, set this to true so the view can handle it accordingly
        };

        return View(detailsViewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Portfolio()
    {
        string? userId = GetUserId();

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(); // If the user is not logged in, return a unauthorized (this should never happen due to the [Authorize] attribute on the base controller)
        }

        // Even though we can use the user ID to directly fetch the portfolio, we use this method to make sure a portfolio gets created if that is where the user visits first
        string portfolioGuid = await investmentService.GetOrCreatePortfolioGuidAsync(userId!);

        // Pulls the portfolio details for projecting into the viewmodel
        PortfolioResponseModel? portfolioResponse = await investmentService.GetPortfolioAsync(portfolioGuid);
        
        if (portfolioResponse == null)
        {
            return NotFound(); // If the portfolio is not found, return a 404 (this should never happen due to the previous method call)
        }

        int currentDay = await investmentService.GetSimulationStatusAsync(portfolioGuid);

        // Sends the portfolio back so metric calculations can be made
        PortfolioMetricsResponseModel portfolioMetrics = await investmentService.CalculatePortfolioMetricsAsync(portfolioResponse, currentDay);

        IEnumerable<PortfolioHoldingsHistoryResponseModel> holdingsHistory =
            await investmentService.GetOrUpdateHoldingsHistoryAsync(portfolioGuid, currentDay, portfolioMetrics.HoldingsValue);

        PortfolioViewModel portfolio = new()
        {
            Day = currentDay,
            Balance = portfolioResponse.Balance,
            HoldingsValue = portfolioMetrics.HoldingsValue,
            TotalPortfolioValue = portfolioMetrics.TotalPortfolioValue,
            PortfolioStocks = portfolioResponse.PortfolioStocks,
            Transactions = portfolioResponse.Transactions,
            HoldingsHistory = holdingsHistory
        };

        return View(portfolio);
    }

    [HttpPost]
    public async Task<IActionResult> AdvanceDay()
    {
        string? userId = GetUserId();

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(); // If the user is not logged in, return a unauthorized (this should never happen due to the [Authorize] attribute on the base controller)
        }

        // Gets the current day from the simulation
        int currentDay = await investmentService.GetSimulationStatusAsync(userId);
    
        // If the day is equal to or higher than 10 notifies the user that they are on the last day of simulation
        if (currentDay >= 10)
        {
            TempData["ErrorMessage"] = "Simulation is already at Day 10!";
            return RedirectToAction(nameof(Portfolio));
        }
    
        // Otherwise it advances the day and gets the new value
        int newDay = await investmentService.AdvanceDayAsync(userId);
    
        if (newDay == 10)
        {
            // If the new value is 10 it notifies the user they reached the last day of the simulation
            TempData["SuccessMessage"] = "You have reached Day 10! Simulation complete.";
        }
        else
        {
            // Otherwise it notifies them which day out of 10 they are on right now
            TempData["SuccessMessage"] = $"Advanced to Day {newDay} of 10.";
        }
    
        return RedirectToAction(nameof(Portfolio));
    }
    
    [HttpPost]
    public async Task<IActionResult> ResetSimulation() // Accept no outside parameters to avoid parameter tampering
    {
        string? userId = GetUserId(); // Uses base controller method to get the user ID
    
        if (string.IsNullOrEmpty(userId))
        {
            return RedirectToPage("/Account/Login", new { area = "Identity" }); // If an attack is done without an actual user the logic will prompt the user to the log-in page
        }

        if (!await investmentService.PortfolioExistsAsync(userId)) // If by any chance they are able to send a false request I utilize the matching guids for user/portfolio and use the base controller's method-found user guid to check if a portfolio exits
        {
            return NotFound(); // If not I return 404 (Will be changed to custom 404 later down the line for exam requirements)
        }

        try
        {
            // Resets the user's portfolio balance, simulation day and clears their transactions, watchlist, and owned assets
            await investmentService.ResetSimulationAsync(userId);
    
            TempData["SuccessMessage"] = "Simulation has been reset to Day 1."; // Displays a message
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while resetting the simulation for user {UserId}.", userId); // Logs the error with the user ID for debugging purposes
            TempData["ErrorMessage"] = "Something went wrong while resetting the simulation! Please try again.";
        }
    
        return RedirectToAction(nameof(Portfolio)); // Returns to portfolio
    }
}