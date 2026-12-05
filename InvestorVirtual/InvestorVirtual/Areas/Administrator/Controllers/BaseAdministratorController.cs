namespace InvestorVirtual.Web.Areas.Administrator.Controllers;

using System.Security.Claims;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

[Area("Administrator")]
[Authorize(Roles = "Administrator")]
public abstract class BaseAdministratorController : Controller
{
    protected string? GetUserId() => User?.FindFirstValue(ClaimTypes.NameIdentifier);
}