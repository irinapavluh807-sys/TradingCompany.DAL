using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using TradingCompany.BL;
using TradingCompany.DTO.Dtos;
using TradingCompany.Mvc.Localization;
using TradingCompany.Mvc.Mapping;
using TradingCompany.Mvc.Models;
using TradingCompany.Mvc.Security;
namespace TradingCompany.Mvc.Controllers;
[Authorize(Roles=AppRoles.Manager)]
public sealed class OrdersController(IWarehouseService warehouse,IOrderWorkflowService workflow,IMapper mapper,ILogger<OrdersController> logger,IStringLocalizer<SharedResource> text):Controller
{
    [HttpGet]public async Task<IActionResult> Index(OrderIndexModel model,CancellationToken ct)
    {
        if(!ModelState.IsValid)return View(model);
        var orders=await Task.Run(()=>warehouse.Orders(model.ActiveOnly),ct);
        var suppliers=workflow.Suppliers().ToDictionary(s=>s.Id,s=>s.Name);
        model.Orders=mapper.Map<List<OrderDisplayModel>>(orders,o=>o.Items[DtoToViewModelProfile.SupplierNamesKey]=suppliers);
        if(!string.IsNullOrWhiteSpace(model.Search))model.Orders=model.Orders.Where(o=>o.Id.ToString().Contains(model.Search.Trim())||o.SupplierName.Contains(model.Search.Trim(),StringComparison.OrdinalIgnoreCase)||o.Notes.Contains(model.Search.Trim(),StringComparison.OrdinalIgnoreCase)).ToList();
        logger.LogDebug("Order search completed with {Count} results",model.Orders.Count);return View(model);
    }
    private OrderDetailsPageModel MapDetails(OrderDetails details)=>mapper.Map<OrderDetailsPageModel>(details,o=>o.Items[DtoToViewModelProfile.SupplierNamesKey]=new Dictionary<int,string>{{details.Supplier.Id,details.Supplier.Name}});
    [HttpGet]public async Task<IActionResult> Details(int id,CancellationToken ct)
    {var details=await workflow.DetailsAsync(id,ct);return details is null?NotFound():View(MapDetails(details));}
    [HttpGet]public IActionResult Create(int? supplierId=null)
    {var model=new OrderEditModel{SupplierId=supplierId};Fill(model);return View(model);}
    [HttpPost,ValidateAntiForgeryToken]public async Task<IActionResult> Create(OrderEditModel model,CancellationToken ct)
    {
        model.Id=0;
        if(ModelState.IsValid)
        {
            try
            {
                var id=await Task.Run(()=>workflow.Save(0,model.SupplierId!.Value,model.ExpectedDate!.Value,model.Notes??"",Requests(model)),ct);
                logger.LogInformation("Order {OrderId} created by {User}",id,User.Identity?.Name);
                TempData["StatusMessage"]=text["OrderCreated"].Value;return RedirectToAction(nameof(Details),new{id});
            }
            catch(BusinessRuleException ex){ModelState.AddModelError("",ex.Message);}
        }
        Fill(model);return View(model);
    }
    [HttpGet]public async Task<IActionResult> Edit(int id,CancellationToken ct)
    {
        var details=await workflow.DetailsAsync(id,ct);if(details is null)return NotFound();
        if(details.Order.Status is "Delivered" or "Cancelled")return RedirectToAction(nameof(Details),new{id});
        var model=new OrderEditModel{Id=id,SupplierId=details.Order.SupplierId,ExpectedDate=details.Order.ExpectedDeliveryDate,Notes=details.Order.Notes,
            Lines=details.Lines.Select(l=>new OrderLineModel{ProductId=l.ProductId,Quantity=l.Quantity}).ToList(),CanEditLines=details.Order.Status=="Draft"};
        Fill(model);return View(model);
    }
    [HttpPost,ValidateAntiForgeryToken]public async Task<IActionResult> Edit(int id,OrderEditModel model,CancellationToken ct)
    {
        using var scope=logger.BeginScope(new Dictionary<string,object>{{"OrderId",id}});
        var stored=await workflow.DetailsAsync(id,ct);if(stored is null)return NotFound();
        model.Id=id;model.SupplierId=stored.Order.SupplierId;model.CanEditLines=stored.Order.Status=="Draft";
        ModelState.Remove(nameof(model.SupplierId));
        if(ModelState.IsValid)
        {
            try
            {
                await Task.Run(()=>workflow.Save(id,stored.Order.SupplierId,model.ExpectedDate!.Value,model.Notes??"",Requests(model)),ct);
                logger.LogInformation("Order {OrderId} updated by {User}",id,User.Identity?.Name);
                TempData["StatusMessage"]=text["OrderSaved"].Value;return RedirectToAction(nameof(Details),new{id});
            }
            catch(BusinessRuleException ex){ModelState.AddModelError("",ex.Message);}
        }
        Fill(model);return View(model);
    }
    [HttpGet]public async Task<IActionResult> Delete(int id,CancellationToken ct)
    {var details=await workflow.DetailsAsync(id,ct);return details is null?NotFound():View(MapDetails(details));}
    [HttpPost,ActionName("Delete"),ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id,CancellationToken ct)
    {
        var details=await workflow.DetailsAsync(id,ct);if(details is null)return NotFound();
        try
        {
            await Task.Run(()=>warehouse.DeleteOrder(id),ct);logger.LogInformation("Order {OrderId} deleted by {User}",id,User.Identity?.Name);
            TempData["StatusMessage"]=text["OrderDeleted"].Value;return RedirectToAction(nameof(Index));
        }
        catch(BusinessRuleException ex){ModelState.AddModelError("",ex.Message);return View("Delete",MapDetails(details));}
    }
    [HttpGet]public async Task<IActionResult> ChangeStatus(int id,CancellationToken ct)
    {var details=await workflow.DetailsAsync(id,ct);if(details is null)return NotFound();var model=new StatusModel{Id=id};FillStatus(model,details.Order.Status);return View(model);}
    [HttpPost,ValidateAntiForgeryToken]public async Task<IActionResult> ChangeStatus(int id,StatusModel model,CancellationToken ct)
    {
        var details=await workflow.DetailsAsync(id,ct);if(details is null)return NotFound();model.Id=id;
        if(ModelState.IsValid)
        {
            try
            {
                await Task.Run(()=>workflow.ChangeStatus(id,model.Status),ct);logger.LogInformation("Order {OrderId} status changed to {Status} by {User}",id,model.Status,User.Identity?.Name);
                TempData["StatusMessage"]=text["StatusChanged"].Value;return RedirectToAction(nameof(Details),new{id});
            }
            catch(BusinessRuleException ex){ModelState.AddModelError("",ex.Message);}
        }
        FillStatus(model,details.Order.Status);return View(model);
    }
    [HttpGet]public IActionResult Products(int supplierId)=>Json(workflow.Products(supplierId).Select(p=>new{p.Id,p.Name,p.Sku,p.UnitPrice}));
    private void Fill(OrderEditModel model)
    {
        model.Suppliers=new SelectList(workflow.Suppliers().Where(s=>model.Id!=0||s.IsActive),"Id","Name",model.SupplierId);
        model.Products=model.SupplierId is >0?workflow.Products(model.SupplierId.Value):[];
    }
    private static List<OrderLineRequest> Requests(OrderEditModel model)=>model.Lines.Select(l=>new OrderLineRequest(l.ProductId,l.Quantity)).ToList();
    private void FillStatus(StatusModel model,string current)
    {
        var options=current switch{"Draft"=>new[]{"Ordered","Cancelled"},"Ordered"=>new[]{"Shipped","Delivered","Cancelled"},"Shipped"=>new[]{"Delivered","Cancelled"},_=>Array.Empty<string>()};
        model.CurrentStatus=current;model.Options=new SelectList(options.Select(s=>new{Value=s,Name=text[s].Value}),"Value","Name");
    }
}
