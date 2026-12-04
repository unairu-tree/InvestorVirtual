using Microsoft.AspNetCore.Mvc;

namespace InvestorVirtual.Web.Areas.Administrator.Controllers
{
    public class StockManagementController : BaseAdministratorController
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
