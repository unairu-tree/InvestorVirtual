namespace InvestorVirtual.Web.ViewModels.Investment;

using System.ComponentModel.DataAnnotations;

using static InvestorVirtual.GCommon.EntityValidation.Stock;

public class SellStockInputModel
{
    [Required]
    [StringLength(TickerMaxLength, MinimumLength = TickerMinLength)]
    public string Ticker { get; set; } = null!;

    [Required]
    [Range(typeof(decimal), MinBuyShares, MaxBuyShares)]
    public decimal Quantity { get; set; }
}