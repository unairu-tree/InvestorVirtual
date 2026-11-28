namespace InvestorVirtual.Services.Core.Data.Investment.Response;

public class TransactionResponseModel
{
    public string Ticker { get; set; } = null!;

    public string CompanyName { get; set; } = null!;

    public string LogoPath { get; set; } = null!;

    public decimal Shares { get; set; }

    public decimal PricePerShare { get; set; }

    public decimal TotalValue { get; set; }

    public int MilestoneStep { get; set; }

    public bool IsBuyOrder { get; set; }
}