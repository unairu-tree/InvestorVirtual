namespace InvestorVirtual.Services.Core;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

using InvestorVirtual.Data.Models;
using InvestorVirtual.Data.Repository.Contracts;
using InvestorVirtual.Services.Core.Contracts;
using InvestorVirtual.Services.Core.Data.Investment.Request;
using InvestorVirtual.Services.Core.Data.Investment.Response;

using static InvestorVirtual.GCommon.ApplicationConstants;

// This is the investing service inheriting and implementing the tasks from the interface
public class InvestmentService(
    IStockRepository stockRepository,
    IEventRepository eventRepository,
    IPortfolioStockRepository portfolioStockRepository,
    IPortfolioRepository portfolioRepository,
    ITransactionRepository transactionRepository,
    IPortfolioHoldingsHistoryRepository portfolioHoldingsHistoryRepository
    ) : IInvestmentService
{
    // Fetching all assets with optional search and sector filters
    public IQueryable<AssetsResponseModel> GetAllAssets(string? searchQuery, string? sector)
    {
        IQueryable<Stock> allStocks = stockRepository
            .AllAsNoTracking(); // Pull all stocks into the expression tree

        if (!string.IsNullOrWhiteSpace(searchQuery)) // If a NAME was given - enters this 'if'
        {
            string searchTerm = searchQuery.Trim().ToLower(); // "Trims" and "ToLowers" the name to normalize it
            allStocks = allStocks
                .Where(s => s.Ticker.ToLower().Contains(searchTerm) ||     // Reverted to using .ToLower() since the previously commited version was unable to be translated by EF Core
                            s.CompanyName.ToLower().Contains(searchTerm)); // Searching both "Ticker" and "Company Name" in order to replicate the feel of searching in apps/sites like "Revolut" and "Yahoo Finance"
        }

        if (!string.IsNullOrWhiteSpace(sector)) // If a SECTOR was given - enters this 'if'
        {
            string sectorTerm = sector.Trim().ToLower(); // Normalizing the term
            allStocks = allStocks
                .Where(s => s.Sector.ToLower().Contains(sectorTerm)); // Attaching it to the expression tree
        }

        return allStocks
            .Select(s => new AssetsResponseModel
            {
                Id = s.Id,
                Ticker = s.Ticker,
                CompanyName = s.CompanyName,
                ShortDescription = s.ShortDescription,
                Sector = s.Sector,
                LogoPath = s.LogoPath,
            });
    }

    // Fetching a single asset by its ticker symbol
    public async Task<AssetsResponseModel?> GetAssetAsync(string ticker)
    {
        ticker = ticker.Trim().ToUpperInvariant(); // Normalizing the ticker to ensure it is in uppercase and has no leading/trailing whitespace

        return await stockRepository
            .AllAsNoTracking()
            .Where(s => s.Ticker == ticker)
            .Select(s => new AssetsResponseModel
            {
                Id = s.Id,
                Ticker = s.Ticker,
                CompanyName = s.CompanyName,
                ShortDescription = s.ShortDescription,
                Sector = s.Sector,
                LogoPath = s.LogoPath,
            })
            .FirstOrDefaultAsync();
    }

    // Fetching all events for a specific stock up to the current day
    public async Task<IEnumerable<EventResponseModel>> GetAllEventsAsync(int stockId, int currentDay)
    {
        return await eventRepository
            .AllAsNoTracking()
            .Where(e => e.Stock.Id == stockId)
            .OrderBy(e => e.Date)
            .ThenBy(e => e.Id)
            .Take(currentDay)
            .Select(e => new EventResponseModel
            {
                Id = e.Id,
                Title = e.Title,
                Date = e.Date,
                Price = e.Price,
                News = e.News,
                Analysis = e.Analysis
            })
            .ToListAsync();
    }

    // Checking if the latest event's price is higher than the previous event's price to determine if the market is bullish or bearish
    public async Task<bool> IsBullishVolumeAsync(string ticker, int currentDay)
    {
        // If we are on day 1, we return true because today's price is higher than 0 (since there was no day before the first day)
        if (currentDay <= 1)
        {
            return true;
        }

        // I could check the ticker here, but this method is called from the details controller where I already have 2 null checks so I can be almost certain that the ticker is given and is legitimate

        ticker = ticker.Trim().ToUpperInvariant(); // Normalizing the ticker to ensure it is in uppercase and has no leading/trailing whitespace

        // Gets a list of the events up to the current day for the given stock ticker, ordered by Date
        List<Event> eventsUpToCurrentDay = await eventRepository
            .AllAsNoTracking()
            .Include(e => e.Price)
            .Where(e => e.Stock.Ticker == ticker)
            .OrderBy(e => e.Date)
            .Take(currentDay)
            .ToListAsync();

        // Gets latest and previous events
        Event latestEvent = eventsUpToCurrentDay[^1]; // Shorthand expression for getting the last element of a list (.Count - 1)
        Event previousEvent = eventsUpToCurrentDay[^2]; // Shorthand expression for getting the second last element of a list (.Count - 2)

        // Compares to see if the market is bullish (latest price > previous price), or bearish (latest price < previous price)
        return latestEvent.Price.PriceValue > previousEvent.Price.PriceValue;
    }

    // Toggling a stock in the user's watchlist. If it exists, it removes it; if it doesn't exist, it adds it.
    public async Task<bool> ToggleWatchlistAsync(string portfolioGuidOrUserId, string ticker)
    {
        ticker = ticker.Trim().ToUpperInvariant(); // Normalizing the ticker to ensure it is in uppercase and has no leading/trailing whitespace

        // Finds a non-deleted stock with the given ticker
        Stock? stock = await stockRepository
            .AllAsNoTracking()
            .FirstOrDefaultAsync(s => s.Ticker == ticker);

        if (stock == null)
        {
            return false;
        }

        // Query the entry so we can check if it exists and make changes to it if it does
        PortfolioStock? existingEntry = await portfolioStockRepository
            .All()
            .FirstOrDefaultAsync(ps => ps.PortfolioGuid == portfolioGuidOrUserId && ps.StockId == stock.Id);

        if (existingEntry != null)
        {
            if (existingEntry.IsInWatchlist)
            {
                // Removes from watchlist
                existingEntry.IsInWatchlist = false;

                if (!existingEntry.IsOwned)
                {
                    // If it is not owned when removing it from the watchlist, erases the entry entirely
                    portfolioStockRepository.Remove(existingEntry);
                }

                await portfolioStockRepository.SaveChangesAsync();
                return false; // No longer in watchlist
            }

            // Adds to watchlist
            existingEntry.IsInWatchlist = true;

            await portfolioStockRepository.SaveChangesAsync();
            return true; // Now bookmarked
        }

        // Adds to watchlist
        PortfolioStock newEntry = new()
        {
            PortfolioGuid = portfolioGuidOrUserId,
            StockId = stock.Id,
            IsInWatchlist = true,
            SharesOwned = 0m
        };

        await portfolioStockRepository.AddAsync(newEntry);
        await portfolioStockRepository.SaveChangesAsync();
        return true; // Now bookmarked
    }

    // Checks if a stock is in the user's watchlist for displaying the correct button state in the UI
    public async Task<bool> IsInWatchlistAsync(string portfolioGuidOrUserId, string ticker)
    {
        ticker = ticker.Trim().ToUpperInvariant(); // Normalizing the ticker to ensure it is in uppercase and has no leading/trailing whitespace

        return await portfolioStockRepository
            .AllAsNoTracking()
            .AnyAsync(ps => ps.PortfolioGuid == portfolioGuidOrUserId
                            && ps.IsInWatchlist
                            && ps.Stock.Ticker == ticker);
    }

    // Checks if a stock is owned by the user for displaying the correct button state in the UI
    public async Task<bool> IsOwnedAsync(string portfolioGuidOrUserId, string ticker)
    {
        ticker = ticker.Trim().ToUpperInvariant(); // Normalizing the ticker to ensure it is in uppercase and has no leading/trailing whitespace

        return await portfolioStockRepository
            .AllAsNoTracking()
            .AnyAsync(ps => ps.PortfolioGuid == portfolioGuidOrUserId
                            && ps.SharesOwned > 0m
                            && ps.Stock.Ticker == ticker);
    }

    // Fetches the user's portfolio GUID or creates a new portfolio if it doesn't exist (portfolio and user guid are tied 1:1)
    public async Task<string> GetOrCreatePortfolioGuidAsync(string userId)
    {
        // Checks to see if a portfolio exists
        Portfolio? portfolio = await portfolioRepository
            .All()
            .FirstOrDefaultAsync(p => p.UserGuid == userId);

        if (portfolio == null) // If not - creates a new portfolio
        {
            portfolio = new Portfolio
            {
                Guid = userId, // Sets matching GUID to user GUID
                UserGuid = userId, // Binds to the user
                Balance = StartingBalance, // Sets starting balance
                Day = StartingDay // Sets the starting day
            };

            await portfolioRepository.AddAsync(portfolio);
            await portfolioRepository.SaveChangesAsync();
        }

        return portfolio.Guid.ToString(); // If yes - returns the portfolio GUID
    }

    // Checks if a portfolio exists for a given GUID
    public async Task<bool> PortfolioExistsAsync(string guid)
    {
        // Checks to see if a portfolio exists
        Portfolio? portfolio = await portfolioRepository
            .AllAsNoTracking()
            .FirstOrDefaultAsync(p => p.Guid == guid);

        if (portfolio == null)
            return false; // If not - return false

        return true; // If it does - return true
    }

    // Fetches the user's portfolio and all of its associated data (watchlist, transactions, balance)
    public async Task<PortfolioResponseModel?> GetPortfolioAsync(string portfolioGuid)
    {
        return await portfolioRepository
        .AllAsNoTracking()
        .Where(p => p.Guid == portfolioGuid)
        .Select(p => new PortfolioResponseModel
        {
            Balance = p.Balance,
            PortfolioStocks = p.PortfolioStocks
                .Where(ps => ps.IsInWatchlist || ps.SharesOwned > 0m)
                .OrderBy(ps => ps.Stock.Ticker) // Default ordering by ticker. Useful for alphabetical ticker ordering on watchlist and owned shares
                .Select(ps => new PortfolioStockResponseModel
                {
                    StockId = ps.StockId,
                    Ticker = ps.Stock.Ticker,
                    CompanyName = ps.Stock.CompanyName,
                    LogoPath = ps.Stock.LogoPath,
                    IsInWatchlist = ps.IsInWatchlist,
                    SharesOwned = ps.SharesOwned,
                    IsOwned = ps.SharesOwned > 0m
                })
                .ToList(),
            Transactions = p.Transactions
                .OrderByDescending(t => t.MilestoneStep) // Ordering by milestone step descending so the latest transactions appear at the top of the list as they normally would inside an app like Revolut
                .ThenBy(t => t.Stock.Ticker) // In case multiple transactions happen per day, ordering them by ticker name alphabetically
                .ThenByDescending(t => t.Id) // Lastly ordering by descending transaction ID in case on a single milestone step the user executes 2 or more transactions for the same ticker
                .Select(t => new TransactionResponseModel
                {
                    Ticker = t.Stock.Ticker,
                    CompanyName = t.Stock.CompanyName,
                    LogoPath = t.Stock.LogoPath,
                    Shares = t.Shares,
                    PricePerShare = t.PricePerShare,
                    TotalValue = t.Shares * t.PricePerShare,
                    MilestoneStep = t.MilestoneStep,
                    IsBuyOrder = t.IsBuyOrder
                })
                .ToList()
        })
        .FirstOrDefaultAsync();
    }

    // Fetches the user's portfolio balance and shares owned for a specific stock, used for buy/sell validations
    public async Task<HoldingsResponseModel> GetHoldingsAsync(string portfolioGuidOrUserId, string ticker)
    {
        // Portfolio is confirmed to exist by usage of the PortfolioExistsAsync method in the API controller (buy and sell)

        ticker = ticker.Trim().ToUpperInvariant(); // Normalizing the ticker to ensure it is in uppercase and has no leading/trailing whitespace

        decimal availableCash = await portfolioRepository
            .AllAsNoTracking()
            .Where(p => p.Guid == portfolioGuidOrUserId)
            .Select(p => p.Balance)
            .FirstOrDefaultAsync();

        decimal ownedShares = await portfolioStockRepository
            .AllAsNoTracking()
            .Where(ps => ps.PortfolioGuid == portfolioGuidOrUserId && ps.Stock.Ticker == ticker)
            .Select(ps => ps.SharesOwned)
            .FirstOrDefaultAsync();

        return new HoldingsResponseModel
        {
            AvailableCash = availableCash,
            OwnedShares = ownedShares
        };
    }

    // Uses the information from the portfolio response model from the controller to run metric calculations
    public async Task<PortfolioMetricsResponseModel> CalculatePortfolioMetricsAsync(PortfolioResponseModel portfolio, int currentDay)
    {
        List<PortfolioStockResponseModel> ownedStocks = portfolio.PortfolioStocks
            .Where(s => s.SharesOwned > 0m || s.IsOwned)
            .ToList();

        List<int> ownedStockIds = ownedStocks
            .Select(s => s.StockId)
            .Distinct()
            .ToList();

        List<Event> currentEvents = await eventRepository
            .AllAsNoTracking()
            .Include(e => e.Price)
            .Where(e => ownedStockIds.Contains(e.StockId))
            .ToListAsync();

        decimal holdingsValue = 0m;
        int skipMilestones = Math.Max(0, currentDay - 1); // Using Math.Max in case current day is ever 0 or negative

        foreach (var stock in ownedStocks)
        {
            Event? latestEvent = currentEvents
                .Where(e => e.StockId == stock.StockId)
                .OrderBy(e => e.Date)
                .Skip(skipMilestones)
                .Take(1)
                .FirstOrDefault();

            decimal currentPrice = latestEvent?.Price?.PriceValue ?? 0m;
            holdingsValue += stock.SharesOwned * currentPrice;
        }

        decimal totalPortfolioValue = portfolio.Balance + holdingsValue;

        return new PortfolioMetricsResponseModel
        {
            HoldingsValue = holdingsValue,
            TotalPortfolioValue = totalPortfolioValue
        };
    }

    // Executes a buy order for a stock, updating the user's portfolio and transaction history
    public async Task<TradeResultResponseModel> BuyStockAsync(BuyStockRequestModel request)
    {
        // Validating the request to ensure it is not null, has a valid ticker, and a positive quantity
        if (request == null || string.IsNullOrWhiteSpace(request.Ticker) || request.Quantity <= 0m)
        {
            return new TradeResultResponseModel
            {
                Success = false,
                ErrorMessage = "Invalid request."
            };
        }

        string ticker = request.Ticker.Trim().ToUpperInvariant(); // Normalizing the ticker to ensure it is in uppercase and has no leading/trailing whitespace

        // Not validating day since it is not passed in the request and is fetched from the DB instead, so it will always be valid
        int currentDay = await portfolioRepository
            .AllAsNoTracking()
            .Where(p => p.Guid == request.UserId)
            .Select(p => p.Day)
            .FirstOrDefaultAsync();

        // Fetching the stock and portfolio from the database, ensuring they exist and are not deleted
        Stock? stock = await stockRepository
            .AllAsNoTracking()
            .FirstOrDefaultAsync(s => s.Ticker == ticker);

        Portfolio? portfolio = await portfolioRepository
            .All()
            .FirstOrDefaultAsync(p => p.Guid == request.UserId);

        if (stock == null || portfolio == null)
        {
            return new TradeResultResponseModel
            {
                Success = false,
                ErrorMessage = portfolio == null
                        ? "Portfolio not found."
                        : "Stock not found."
            };
        }

        // Fetching the current price of the stock based on the latest event for the current day
        decimal currentPrice = await eventRepository
            .AllAsNoTracking()
            .Where(e => e.StockId == stock.Id)
            .OrderBy(e => e.Date)
            .Skip(Math.Max(0, currentDay - 1)) // Using Math.Max in case current day is ever 0 or negative
            .Select(e => e.Price.PriceValue)
            .FirstOrDefaultAsync();

        if (currentPrice <= 0m)
        {
            return new TradeResultResponseModel
            {
                Success = false,
                ErrorMessage = "Current price is invalid."
            };
        }

        // Calculating the total cost of the purchase based on the current price and requested quantity
        decimal totalCost = currentPrice * request.Quantity;

        // Starting a database transaction to ensure atomicity of the buy operation
        await using IDbContextTransaction dbTransaction = await portfolioRepository.BeginTransactionAsync();

        try
        {
            // Checking if the user has sufficient funds to complete the purchase
            if (totalCost > portfolio.Balance)
            {
                return new TradeResultResponseModel
                {
                    Success = false,
                    ErrorMessage = "Insufficient funds."
                };
            }

            portfolio.Balance -= totalCost;

            // Checking if the stock is already in the user's portfolio, and if so, updating the shares owned; otherwise, creating a new portfolio stock entry
            PortfolioStock? portfolioStock = await portfolioStockRepository
                .All()
                .FirstOrDefaultAsync(ps => ps.PortfolioGuid == portfolio.Guid && ps.StockId == stock.Id);

            if (portfolioStock == null)
            {
                portfolioStock = new PortfolioStock
                {
                    PortfolioGuid = portfolio.Guid,
                    StockId = stock.Id,
                    SharesOwned = request.Quantity,
                    IsInWatchlist = false
                };

                await portfolioStockRepository.AddAsync(portfolioStock);

            }
            else
            {
                portfolioStock.SharesOwned += request.Quantity;
            }

            // Creating a new transaction record to log the buy order
            Transaction newTransaction = new Transaction
            {
                PortfolioId = portfolio.Guid,
                StockId = stock.Id,
                Shares = request.Quantity,
                PricePerShare = currentPrice,
                MilestoneStep = currentDay,
                IsBuyOrder = true
            };

            // Adding the new transaction to the database and committing the transaction to ensure all changes are saved atomically
            await transactionRepository.AddAsync(newTransaction);
            await portfolioRepository.SaveChangesAsync();
            await dbTransaction.CommitAsync();

            // Determining the correct word to use for "share" based on the quantity purchased for proper grammar in the response message
            string shareWord = request.Quantity == 1m ? "share" : "shares";

            // Returning a successful response indicating the purchase was completed
            return new TradeResultResponseModel
            {
                Success = true,
                Message = $"Bought {request.Quantity:0.########} {shareWord} of {ticker}."
            };
        }
        catch
        {
            // Rolling back the transaction in case of any errors during the buy operation to ensure data integrity
            await dbTransaction.RollbackAsync();

            // Returning a failure response indicating that the buy order could not be completed due to a database error
            return new TradeResultResponseModel
            {
                Success = false,
                ErrorMessage = "Could not complete buy order due to a database error."
            };
        }
    }

    // Executes a sell order for a stock, updating the user's portfolio and transaction history
    public async Task<TradeResultResponseModel> SellStockAsync(SellStockRequestModel request)
    {
        // Validating the request to ensure it is not null, has a valid ticker, and a positive quantity
        if (request == null || string.IsNullOrWhiteSpace(request.Ticker) || request.Quantity <= 0m)
        {
            return new TradeResultResponseModel
            {
                Success = false,
                ErrorMessage = "Invalid request."
            };
        }

        string ticker = request.Ticker.Trim().ToUpperInvariant(); // Normalizing the ticker to ensure it is in uppercase and has no leading/trailing whitespace

        // Not validating day since it is not passed in the request and is fetched from the DB instead, so it will always be valid
        int currentDay = await portfolioRepository
            .AllAsNoTracking()
            .Where(p => p.Guid == request.UserId)
            .Select(p => p.Day)
            .FirstOrDefaultAsync();

        // Fetching the stock and portfolio from the database, ensuring they exist and are not deleted
        Stock? stock = await stockRepository
            .AllAsNoTracking()
            .FirstOrDefaultAsync(s => s.Ticker == ticker);

        Portfolio? portfolio = await portfolioRepository
            .All()
            .FirstOrDefaultAsync(p => p.Guid == request.UserId);

        if (stock == null || portfolio == null)
        {
            return new TradeResultResponseModel
            {
                Success = false,
                ErrorMessage = portfolio == null
                        ? "Portfolio not found."
                        : "Stock not found."
            };
        }

        // Fetching the current price of the stock based on the latest event for the current day
        decimal currentPrice = await eventRepository
            .AllAsNoTracking()
            .Where(e => e.StockId == stock.Id)
            .OrderBy(e => e.Date)
            .Skip(Math.Max(0, currentDay - 1)) // Using Math.Max in case current day is ever 0 or negative
            .Select(e => e.Price.PriceValue)
            .FirstOrDefaultAsync();

        if (currentPrice <= 0m)
        {
            return new TradeResultResponseModel
            {
                Success = false,
                ErrorMessage = "Current price is invalid."
            };
        }

        // Calculating the total proceeds from the sale based on the current price and requested quantity
        decimal totalProceeds = currentPrice * request.Quantity;

        // Starting a database transaction to ensure atomicity of the buy operation
        await using IDbContextTransaction dbTransaction = await portfolioRepository.BeginTransactionAsync();

        try
        {
            // Checking if the user owns enough shares of the stock to complete the sale
            PortfolioStock? portfolioStock = await portfolioStockRepository
                .All()
                .FirstOrDefaultAsync(ps => ps.PortfolioGuid == portfolio.Guid && ps.StockId == stock.Id);

            if (portfolioStock == null || portfolioStock.SharesOwned < request.Quantity)
            {
                return new TradeResultResponseModel
                {
                    Success = false,
                    ErrorMessage = portfolioStock == null
                        ? "You do not own any shares of this stock."
                        : "Insufficient shares to sell."
                };

            }

            portfolioStock.SharesOwned -= request.Quantity;
            portfolio.Balance += totalProceeds;

            // If the user has sold all shares of the stock and it is not in their watchlist, remove the portfolio stock entry entirely
            if (portfolioStock.SharesOwned == 0m && !portfolioStock.IsInWatchlist)
            {
                portfolioStockRepository.Remove(portfolioStock);
            }

            // Creating a new transaction record to log the buy order
            Transaction newTransaction = new Transaction
            {
                PortfolioId = portfolio.Guid,
                StockId = stock.Id,
                Shares = request.Quantity,
                PricePerShare = currentPrice,
                MilestoneStep = currentDay,
                IsBuyOrder = false
            };

            // Adding the new transaction to the database and committing the transaction to ensure all changes are saved atomically
            await transactionRepository.AddAsync(newTransaction);
            await portfolioRepository.SaveChangesAsync();
            await dbTransaction.CommitAsync();

            // Determining the correct word to use for "share" based on the quantity purchased for proper grammar in the response message
            string shareWord = request.Quantity == 1m ? "share" : "shares";

            // Returning a successful response indicating the purchase was completed
            return new TradeResultResponseModel
            {
                Success = true,
                Message = $"Sold {request.Quantity:0.########} {shareWord} of {ticker}."
            };
        }
        catch
        {
            // Rolling back the transaction in case of any errors during the buy operation to ensure data integrity
            await dbTransaction.RollbackAsync();

            // Returning a failure response indicating that the buy order could not be completed due to a database error
            return new TradeResultResponseModel
            {
                Success = false,
                ErrorMessage = "Could not complete sale order due to a database error."
            };
        }
    }

    // This method sends the current day from the database up for the controller to use
    public async Task<int> GetSimulationStatusAsync(string portfolioGuidOrUserId)
    {
        return await portfolioRepository
        .AllAsNoTracking()
        .Where(p => p.Guid == portfolioGuidOrUserId)
        .Select(p => p.Day)
        .FirstOrDefaultAsync();
    }

    // This method is used by the controller's specific action that is tied to specific buttons in the view
    public async Task<int> AdvanceDayAsync(string portfolioGuidOrUserId)
    {
        Portfolio? portfolio = await portfolioRepository
        .All()
        .FirstOrDefaultAsync(p => p.Guid == portfolioGuidOrUserId);

        if (portfolio == null)
        {
            return 0;
        }

        if (portfolio.Day < MaxSimulationDays)
        {
            portfolio.Day++;
            await portfolioRepository.SaveChangesAsync();
        }

        return portfolio.Day;
    }

    // Resets the user's portfolio to the starting balance and removes all transactions
    public async Task ResetSimulationAsync(string portfolioGuidOrUserId)
    {
        Portfolio? currentPortfolio = await portfolioRepository
            .All()
            .FirstOrDefaultAsync(p => p.Guid == portfolioGuidOrUserId);

        if (currentPortfolio == null)
        {
            return; // Defensive safety check
        }

        List<PortfolioHoldingsHistory> portfolioHoldingsHistory = await portfolioHoldingsHistoryRepository
            .All()
            .Where(phh => phh.PortfolioGuid == portfolioGuidOrUserId)
            .ToListAsync();

        // Resets the starting balance, the starting day, and holding history
        currentPortfolio.Balance = StartingBalance;
        currentPortfolio.Day = StartingDay;
        portfolioHoldingsHistoryRepository.RemoveRange(portfolioHoldingsHistory);

        // Gets the list of portfolio stocks mapping table to remove
        IEnumerable<PortfolioStock> portfolioStocksToRemove = await portfolioStockRepository
            .All()
            .Where(ps => ps.PortfolioGuid == currentPortfolio.Guid)
            .ToListAsync();

        // Gets the list of transactions to remove
        IEnumerable<Transaction> transactionsToRemove = await transactionRepository
            .All()
            .Where(t => t.PortfolioId == currentPortfolio.Guid)
            .ToListAsync();

        if (portfolioStocksToRemove.Count() > 0)
        {
            // Resets the portfolio stocks mapping table
            portfolioStockRepository.RemoveRange(portfolioStocksToRemove);
        }

        if (transactionsToRemove.Count() > 0)
        {
            // Resets the transactions list
            transactionRepository.RemoveRange(transactionsToRemove);
        }

        await portfolioRepository.SaveChangesAsync();
    }

    // Computes day-over-day percentage change up to currentDay for all assets or a specific subset of stock IDs
    public async Task<Dictionary<int, decimal>> GetAssetsPerformanceAsync(int currentDay, IEnumerable<int>? stockIds = null)
    {
        // Initialize the dictionary
        Dictionary<int, decimal> result = new();

        // Guardrail to set performance to 0% on the first day since it has no past day to measure by
        if (currentDay <= 1)
        {
            if (stockIds != null)
            {
                foreach (int id in stockIds.Distinct())
                {
                    result[id] = 0m;
                }
            }

            return result;
        }

        // Creates a list of the submitted ids inside the method args
        List<int>? targetIds = stockIds?
            .Where(id => id > 0)
            .Distinct()
            .ToList();

        // Guardrail in case there are submitted stock IDs but they failed to be inserted into the list
        if (stockIds != null && targetIds!.Count == 0)
        {
            return result;
        }

        // Builds a query of the events with prices included for the calculations later
        IQueryable<Event> eventsQuery = eventRepository
            .AllAsNoTracking()
            .Include(e => e.Price);

        // If there are target IDs fills the event query with events that correspond to the given stock IDs
        if (targetIds != null)
        {
            eventsQuery = eventsQuery.Where(e => targetIds.Contains(e.StockId));
        }

        // Materializes the events into a list
        List<Event> events = await eventsQuery.ToListAsync();

        // Creates a dictionary that will organize the events by their respective stock ID relations
        Dictionary<int, List<Event>> eventsByStock = new();
        foreach (Event ev in events)
        {
            // If there is no entry yet - creates one
            if (!eventsByStock.TryGetValue(ev.StockId, out List<Event>? stockEvents))
            {
                stockEvents = new List<Event>();
                eventsByStock[ev.StockId] = stockEvents;
            }

            // Adds to entry
            stockEvents.Add(ev);
        }

        foreach ((int stockId, List<Event> stockEvents) in eventsByStock)
        {
            // Orders the events chronologically for each stock and takes as much of them as the current day's number
            List<Event> orderedEvents = stockEvents
                .OrderBy(e => e.Date)
                .ThenBy(e => e.Id)
                .Take(currentDay)
                .ToList();

            // Even though the day was checked higher in the code, in case there are stocks with less events than others (a single event) but the day is higher, said stock should have its performance set to 0%
            if (orderedEvents.Count < 2)
            {
                result[stockId] = 0m;
                continue;
            }

            // Pulls the current and previous prices
            decimal previousPrice = orderedEvents[^2].Price?.PriceValue ?? 0m;
            decimal currentPrice = orderedEvents[^1].Price?.PriceValue ?? 0m;

            // Guardrail for a faulty price on the past day
            if (previousPrice <= 0m)
            {
                result[stockId] = 0m;
                continue;
            }

            // Calculates the performance into a percentage
            result[stockId] = ((currentPrice - previousPrice) / previousPrice) * 100m;
        }

        // If there was a requested stock, but it had no events it gets added to the final list, but with 0% performance
        if (targetIds != null)
        {
            foreach (int id in targetIds)
            {
                result.TryAdd(id, 0m);
            }
        }

        return result;
    }

    // Convenience wrapper to get day-over-day percentage performance for a single ticker
    public async Task<decimal> GetAssetPerformanceAsync(string ticker, int currentDay)
    {
        // Guardrail against empty tickers and days below 1, which both shouldn't be possible unless there has been tampering
        // Also returns 0 performance early for any stock on day 1 (since no previous day exists to compare to)
        if (string.IsNullOrWhiteSpace(ticker) || currentDay <= 1)
        {
            return 0m;
        }

        string normalizedTicker = ticker.Trim().ToUpperInvariant();  // Normalizing the ticker to ensure it is in uppercase and has no leading/trailing whitespace

        // Gets the stock ID based on the provided ticker
        int? stockId = await stockRepository
            .AllAsNoTracking()
            .Where(s => s.Ticker == normalizedTicker)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync();

        // Another guardrail agains a null stock for that ticker (potentially catching a correct ticker, but a soft-deleted stock)
        if (stockId == null)
        {
            return 0m;
        }

        // Pulls a singular performance check for target stock
        Dictionary<int, decimal> map = await GetAssetsPerformanceAsync(currentDay, [stockId.Value]);
        return map.GetValueOrDefault(stockId.Value, 0m);
    }

    // Ensures a holdings history entry exists for the current day, updates its value, and returns ordered history up to that day
    public async Task<IEnumerable<PortfolioHoldingsHistoryResponseModel>> GetOrUpdateHoldingsHistoryAsync(string portfolioGuid, int currentDay, decimal currentHoldingsValue)
    {
        if (string.IsNullOrWhiteSpace(portfolioGuid) || currentDay <= 0 || currentDay > 10)
        {
            return Enumerable.Empty<PortfolioHoldingsHistoryResponseModel>();
        }

        PortfolioHoldingsHistory? existingEntry = await portfolioHoldingsHistoryRepository
            .All()
            .FirstOrDefaultAsync(phh => phh.PortfolioGuid == portfolioGuid && phh.Day == currentDay);

        if (existingEntry == null)
        {
            existingEntry = new PortfolioHoldingsHistory
            {
                PortfolioGuid = portfolioGuid,
                Day = currentDay,
                HoldingsValue = currentHoldingsValue
            };

            await portfolioHoldingsHistoryRepository.AddAsync(existingEntry);
        }
        else
        {
            existingEntry.HoldingsValue = currentHoldingsValue;
            portfolioHoldingsHistoryRepository.Update(existingEntry);
        }

        await portfolioHoldingsHistoryRepository.SaveChangesAsync();

        return await portfolioHoldingsHistoryRepository
            .AllAsNoTracking()
            .Where(phh => phh.PortfolioGuid == portfolioGuid && phh.Day <= currentDay)
            .OrderBy(phh => phh.Day)
            .Select(phh => new PortfolioHoldingsHistoryResponseModel
            {
                PortfolioGuid = phh.PortfolioGuid,
                Day = phh.Day,
                HoldingsValue = phh.HoldingsValue
            })
            .ToListAsync();
    }
}