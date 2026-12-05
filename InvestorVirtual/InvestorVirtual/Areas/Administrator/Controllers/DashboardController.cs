namespace InvestorVirtual.Web.Areas.Administrator.Controllers;

using Microsoft.AspNetCore.Mvc;

using InvestorVirtual.Services.Core.Contracts;
using InvestorVirtual.Web.Areas.Administrator.ViewModels;
using InvestorVirtual.Services.Core.Data.Administrator.Response;

public class DashboardController(IAdministratorService administratorService) : BaseAdministratorController
{
    [HttpGet]
    public IActionResult Index()
    {
        AnalyticsResponseModel response = administratorService.GetAnalyticsAsync();

        AnalyticsViewModel analytics = new()
        {
            TotalUsers = response.TotalUsers,
            TotalAssets = response.TotalAssets,
            TotalInvestments = response.TotalInvestments,
            TotalTransactions = response.TotalTransactions,
            TotalLearningTerms = response.TotalLearningTerms
        };

        return View(analytics);
    }
}