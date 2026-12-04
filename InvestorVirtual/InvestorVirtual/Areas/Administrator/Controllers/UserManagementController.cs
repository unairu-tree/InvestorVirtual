namespace InvestorVirtual.Web.Areas.Administrator.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;

public class UserManagementController() : BaseAdministratorController
{
    public IActionResult Index()
    {
        return View();
    }
}