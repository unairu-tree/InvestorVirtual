namespace InvestorVirtual.Data.Repository;

using InvestorVirtual.Data.Models;
using InvestorVirtual.Data.Repository.Common;
using InvestorVirtual.Data.Repository.Contracts;

public class PortfolioHoldingsHistoryRepository(ApplicationDbContext context) : BaseRepository<PortfolioHoldingsHistory>(context), IPortfolioHoldingsHistoryRepository
{

}