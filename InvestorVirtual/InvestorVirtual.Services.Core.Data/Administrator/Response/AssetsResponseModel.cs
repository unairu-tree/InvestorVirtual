namespace InvestorVirtual.Services.Core.Data.Administrator.Response;

public class AssetsResponseModel
{
    public int Id { get; set; }

    public string Ticker { get; set; } = null!;

    public string CompanyName { get; set; } = null!;

    public string LogoPath { get; set; } = null!;

    public bool IsDeleted { get; set; }
}