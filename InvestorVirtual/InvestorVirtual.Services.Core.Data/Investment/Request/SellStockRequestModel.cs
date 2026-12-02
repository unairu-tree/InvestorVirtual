namespace InvestorVirtual.Services.Core.Data.Investment.Request;

using System.ComponentModel.DataAnnotations;

using static InvestorVirtual.GCommon.EntityValidation.Stock;

public class SellStockRequestModel
{
    [Required]
    public string UserId { get; set; } = null!;

    [Required]
    [StringLength(TickerMaxLength, MinimumLength = TickerMinLength)]
    public string Ticker { get; set; } = null!;

    [Range(typeof(decimal), MinBuyShares, MaxBuyShares)]
    public decimal Quantity { get; set; }
}