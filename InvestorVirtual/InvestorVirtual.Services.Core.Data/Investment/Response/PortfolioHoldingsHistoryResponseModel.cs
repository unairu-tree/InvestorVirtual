namespace InvestorVirtual.Services.Core.Data.Investment.Response;

public class PortfolioHoldingsHistoryResponseModel
{
    public string PortfolioGuid { get; set; } = null!;

    public int Day { get; set; }

    public decimal HoldingsValue { get; set; }
}