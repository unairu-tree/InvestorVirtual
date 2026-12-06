namespace InvestorVirtual.Data.Models;

using Microsoft.EntityFrameworkCore;

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

using static InvestorVirtual.GCommon.ApplicationConstants;

[Comment("This is a child/helper entity model that will link to each portfolio and hold their holdings history. Specifically made to cure the bane of not being able to display the portfolio chart properly")]
public class PortfolioHoldingsHistory
{
    [Key]
    public int Id { get; set; }

    [Required]
    [ForeignKey(nameof(Portfolio))]
    [Comment("The GUID of the portfolio to which this stock belongs.")]
    public string PortfolioGuid { get; set; } = null!;

    public virtual Portfolio Portfolio { get; set; } = null!;

    [Comment("Maps the current ID entry to the current day")]
    public int Day { get; set; }

    [Column(TypeName = DefaultDecimalColumnType)]
    [Comment("Holds the final holding for that day. Will be accessed to be edited and to fuel the chart visualization")]
    public decimal HoldingsValue { get; set; }
}