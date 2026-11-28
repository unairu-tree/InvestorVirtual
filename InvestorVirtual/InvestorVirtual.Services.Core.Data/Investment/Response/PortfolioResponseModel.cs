namespace InvestorVirtual.Services.Core.Data.Investment.Response;

// Data flow from the database (trusted) to the client (untrusted)
public class PortfolioResponseModel
{
    public decimal Balance { get; set; }

    public IEnumerable<PortfolioStockResponseModel> PortfolioStocks { get; set; } = new List<PortfolioStockResponseModel>();

    public IEnumerable<TransactionResponseModel> Transactions { get; set; } = new List<TransactionResponseModel>();
}