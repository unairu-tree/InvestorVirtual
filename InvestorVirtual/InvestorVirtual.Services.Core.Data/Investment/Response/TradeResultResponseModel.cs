namespace InvestorVirtual.Services.Core.Data.Investment.Response;

public class TradeResultResponseModel
{
    public bool Success { get; set; }

    public string? Message { get; set; }

    public string? ErrorMessage { get; set; }
}