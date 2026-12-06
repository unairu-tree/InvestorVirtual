using InvestorVirtual.Services.Core.Data.Investment.Response;

namespace InvestorVirtual.Web.ViewModels.Investment;

public class PortfolioViewModel
{
    public int Day { get; set; }

    public decimal Balance { get; set; }

    public decimal HoldingsValue { get; set; }

    public decimal TotalPortfolioValue { get; set; }

    public IEnumerable<PortfolioStockResponseModel> PortfolioStocks { get; set; } = new List<PortfolioStockResponseModel>();

    public IEnumerable<TransactionResponseModel> Transactions { get; set; } = new List<TransactionResponseModel>();

    public IEnumerable<PortfolioHoldingsHistoryResponseModel> HoldingsHistory { get; set; } = new List<PortfolioHoldingsHistoryResponseModel>();
}