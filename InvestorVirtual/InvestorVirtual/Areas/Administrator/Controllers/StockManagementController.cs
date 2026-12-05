namespace InvestorVirtual.Web.Areas.Administrator.Controllers;

using Microsoft.AspNetCore.Mvc;

using InvestorVirtual.Services.Core.Contracts;
using InvestorVirtual.Web.Areas.Administrator.ViewModels;
using InvestorVirtual.Services.Core.Data.Administrator.Response;

public class StockManagementController(IAdministratorService administratorService) : BaseAdministratorController
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        IEnumerable<AssetsResponseModel> assets = await administratorService.GetAllAssets();

        List<AssetsViewModel> model = assets
            .Select(asset => new AssetsViewModel
            {
                Id = asset.Id,
                Ticker = asset.Ticker,
                CompanyName = asset.CompanyName,
                LogoPath = asset.LogoPath,
                IsDeleted = asset.IsDeleted
            })
            .ToList();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delist(int id)
    {
        bool success = await administratorService.DelistAssetAsync(id);
        TempData[success ? "SuccessMessage" : "ErrorMessage"] = success
            ? "Asset delisted and connected events hidden!"
            : "Unable to delist asset!";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Relist(int id)
    {
        bool success = await administratorService.ListAssetAsync(id);
        TempData[success ? "SuccessMessage" : "ErrorMessage"] = success
            ? "Asset and connected events recovered!"
            : "Unable to recover asset!";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string ticker)
    {
        bool success = await administratorService.DeleteAssetAsync(ticker);
        TempData[success ? "SuccessMessage" : "ErrorMessage"] = success
            ? "Asset permanently deleted!"
            : "Unable to delete asset!";

        return RedirectToAction(nameof(Index));
    }
}