namespace InvestorVirtual.Web.Areas.Administrator.Controllers;

using Microsoft.AspNetCore.Mvc;

public class DashboardController : BaseAdministratorController
{
    public IActionResult Index()
    {
        return View();
    }
}