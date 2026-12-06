namespace InvestorVirtual.Web.ViewModels.Investment;

public class AssetsViewModel
{
    public string Ticker { get; set; } = null!;

    public string CompanyName { get; set; } = null!;

    public string Sector { get; set; } = null!;

    public string LogoPath { get; set; } = null!;

    public decimal PerformancePercent { get; set; }
}