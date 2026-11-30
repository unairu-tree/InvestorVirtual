namespace InvestorVirtual.Services.Core.Data.Investment.Response;

// Data flow from the database (trusted) to the client (untrusted)
public class PortfolioStockResponseModel
{
    public int StockId { get; set; }

    public string Ticker { get; set; } = null!;

    public string CompanyName { get; set; } = null!;

    public string LogoPath { get; set; } = null!;

    public bool IsInWatchlist { get; set; }

    public decimal SharesOwned { get; set; }

    public bool IsOwned { get; set; }
}