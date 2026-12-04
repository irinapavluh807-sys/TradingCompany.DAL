using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TradingCompany.BL;
using TradingCompany.Mvc.Models;
using TradingCompany.Mvc.Security;
namespace TradingCompany.Mvc.Controllers;
[AllowAnonymous]
public sealed class CatalogController(ICatalogService catalog,IMapper mapper):Controller
{
    public IActionResult Index(string? search)
    {
        if(search?.Length>150){ModelState.AddModelError("search","Пошук: максимум 150 символів.");return View(new List<ProductDisplayModel>());}
        ViewData["Search"]=search;return View(mapper.Map<List<ProductDisplayModel>>(catalog.Search(search)));
    }
    public IActionResult Details(int id){var product=catalog.GetById(id);return product is null?NotFound():View(mapper.Map<ProductDisplayModel>(product));}
}
[Authorize(Roles=AppRoles.Manager)]
public sealed class InventoryController(IWarehouseService warehouse):Controller
{
    public async Task<IActionResult> Index(InventoryModel model,CancellationToken ct)
    {
        if(!Enum.IsDefined(model.Sort))ModelState.AddModelError(nameof(model.Sort),"Некоректне сортування.");
        if(ModelState.IsValid)model.Items=await Task.Run(()=>warehouse.Inventory(model.Search??"",model.Sort,model.Descending),ct);
        return View(model);
    }
}
