namespace InvestorVirtual.Web.Areas.Administrator.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

[Area("Administrator")]
[Authorize(Roles = "Administrator")]
public abstract class BaseAdministratorController : Controller
{
    
}