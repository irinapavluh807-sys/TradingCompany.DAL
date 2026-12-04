using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
namespace TradingCompany.Mvc.Models;
public sealed class LoginModel
{
    [Required(ErrorMessage="Required"),StringLength(60,ErrorMessage="MaxLength"),Display(Name="Login")]
    public string Login { get; set; }="";
    [Required(ErrorMessage="Required"),StringLength(128,ErrorMessage="MaxLength"),DataType(DataType.Password),Display(Name="Password")]
    public string Password { get; set; }="";
    [Display(Name="RememberMe")] public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}
public sealed class RegisterModel
{
    [Required(ErrorMessage="Required"),StringLength(60,MinimumLength=3,ErrorMessage="Length"),RegularExpression(@"[A-Za-z0-9_.-]+",ErrorMessage="LoginCharacters"),Remote("CheckLogin","Account",ErrorMessage="LoginTaken"),Display(Name="Login")]
    public string Login { get; set; }="";
    [Required(ErrorMessage="Required"),StringLength(150,MinimumLength=2,ErrorMessage="Length"),Display(Name="FullName")]
    public string FullName { get; set; }="";
    [Required(ErrorMessage="Required"),EmailAddress(ErrorMessage="InvalidEmail"),StringLength(254,ErrorMessage="MaxLength"),Display(Name="Email")]
    public string Email { get; set; }="";
    [Required(ErrorMessage="Required"),StringLength(128,MinimumLength=8,ErrorMessage="Length"),RegularExpression(@"^(?=.*[A-Za-z])(?=.*[0-9]).+$",ErrorMessage="PasswordCharacters"),DataType(DataType.Password),Display(Name="Password")]
    public string Password { get; set; }="";
    [Required(ErrorMessage="Required"),Compare(nameof(Password),ErrorMessage="PasswordsMatch"),DataType(DataType.Password),Display(Name="ConfirmPassword")]
    public string ConfirmPassword { get; set; }="";
}
public sealed class ChangePasswordModel
{
    [Required(ErrorMessage="Required"),StringLength(128,ErrorMessage="MaxLength"),DataType(DataType.Password),Display(Name="CurrentPassword")]
    public string CurrentPassword { get; set; }="";
    [Required(ErrorMessage="Required"),StringLength(128,MinimumLength=8,ErrorMessage="Length"),RegularExpression(@"^(?=.*[A-Za-z])(?=.*[0-9]).+$",ErrorMessage="PasswordCharacters"),DataType(DataType.Password),Display(Name="NewPassword")]
    public string NewPassword { get; set; }="";
    [Required(ErrorMessage="Required"),Compare(nameof(NewPassword),ErrorMessage="PasswordsMatch"),DataType(DataType.Password),Display(Name="ConfirmPassword")]
    public string ConfirmPassword { get; set; }="";
}
public sealed class DeliveryDateAttribute:ValidationAttribute,IClientModelValidator
{
    public DeliveryDateAttribute()=>ErrorMessage="InvalidDate";
    protected override ValidationResult? IsValid(object? value,ValidationContext context)
    {
        if(value is not DateTime date)return new ValidationResult(ErrorMessage);
        var time=context.GetService(typeof(TimeProvider))as TimeProvider??TimeProvider.System;
        // Existing orders can retain a past delivery date; the BL checks their actual order date.
        var model=(OrderEditModel)context.ObjectInstance;
        var request=context.GetService(typeof(IHttpContextAccessor)) as IHttpContextAccessor;
        var editing=string.Equals(request?.HttpContext?.GetRouteValue("action")?.ToString(),"Edit",StringComparison.OrdinalIgnoreCase);
        return date.Year>=2000&&(editing||model.Id!=0||date.Date>=time.GetLocalNow().Date)?ValidationResult.Success:new ValidationResult("InvalidDate");
    }
    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes.TryAdd("data-val","true");context.Attributes.TryAdd("data-val-deliverydate","Перевірте дату доставки / Check delivery date");
        var model=context.ActionContext.RouteData.Values["action"]?.ToString();
        context.Attributes.TryAdd("data-val-deliverydate-new",string.Equals(model,"Create",StringComparison.OrdinalIgnoreCase)?"true":"false");
    }
}
public sealed class OrderLineModel
{
    [Range(1,int.MaxValue,ErrorMessage="SelectProduct"),Display(Name="Product")]public int ProductId{get;set;}
    [Range(1,int.MaxValue,ErrorMessage="PositiveQuantity"),Display(Name="Quantity")]public int Quantity{get;set;}=1;
}
public sealed class OrderEditModel:IValidatableObject
{
    [BindNever]public int Id{get;set;}
    [Required(ErrorMessage="Required"),Range(1,int.MaxValue,ErrorMessage="SelectSupplier"),Display(Name="Supplier")]public int? SupplierId{get;set;}
    [Required(ErrorMessage="Required"),DeliveryDate,DataType(DataType.Date),Display(Name="DeliveryDate")]public DateTime? ExpectedDate{get;set;}=DateTime.Today.AddDays(7);
    [StringLength(500,ErrorMessage="MaxLength"),Display(Name="Notes")]public string? Notes{get;set;}
    public List<OrderLineModel> Lines{get;set;}=[new()];
    [BindNever,ValidateNever]public SelectList Suppliers{get;set;}=new(Array.Empty<object>());
    [BindNever,ValidateNever]public IReadOnlyList<TradingCompany.DTO.Models.Product> Products{get;set;}=[];
    [BindNever]public bool CanEditLines{get;set;}=true;
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        var text=context.GetService(typeof(Microsoft.Extensions.Localization.IStringLocalizer<TradingCompany.Mvc.Localization.SharedResource>)) as Microsoft.Extensions.Localization.IStringLocalizer<TradingCompany.Mvc.Localization.SharedResource>;
        if(Lines.Count==0)yield return new(text?["AddAtLeastOneProduct"].Value??"Додайте хоча б один товар.",[nameof(Lines)]);
        if(Lines.Select(l=>l.ProductId).Distinct().Count()!=Lines.Count)yield return new(text?["DuplicateProduct"].Value??"Товар повторюється.",[nameof(Lines)]);
    }
}
public sealed class OrderDisplayModel
{
    public int Id{get;set;}public string SupplierName{get;set;}="";public string Status{get;set;}="";
    public DateTime OrderDate{get;set;}public DateTime? ExpectedDeliveryDate{get;set;}public string Notes{get;set;}="";
}
public sealed class OrderIndexModel
{
    public bool ActiveOnly{get;set;}=true;
    [StringLength(150,ErrorMessage="MaxLength"),Display(Name="Search")]public string? Search{get;set;}
    public List<OrderDisplayModel> Orders{get;set;}=[];
}
public sealed class InventoryModel
{
    [StringLength(150,ErrorMessage="MaxLength"),Display(Name="Search")]public string? Search{get;set;}
    public TradingCompany.DTO.Dtos.InventorySortField Sort{get;set;}=TradingCompany.DTO.Dtos.InventorySortField.Name;
    public bool Descending{get;set;}
    public IReadOnlyList<TradingCompany.DTO.Dtos.InventoryItem> Items{get;set;}=[];
}
public sealed class StatusModel
{
    [BindNever]public int Id{get;set;}
    [Required(ErrorMessage="Required"),Display(Name="Status")]public string Status{get;set;}="";
    [BindNever,ValidateNever]public SelectList Options{get;set;}=new(Array.Empty<object>());
    [BindNever]public string CurrentStatus{get;set;}="";
}
public sealed class ProductDisplayModel
{
    public int Id{get;set;}public string Name{get;set;}="";public string Sku{get;set;}="";
    public string Description{get;set;}="";public decimal UnitPrice{get;set;}public string UnitOfMeasure{get;set;}="";
}
public sealed record StatusPageModel(int Code,string OriginalPath,string RequestId);
public sealed class OrderLineDisplayModel
{
    public int ProductId{get;set;}public string Sku{get;set;}="";public string Name{get;set;}="";
    public int Quantity{get;set;}public decimal UnitPrice{get;set;}public decimal Total{get;set;}
}
public sealed class OrderDetailsPageModel
{
    public OrderDisplayModel Header{get;set;}=new();public string ManagerName{get;set;}="";
    public string SupplierContact{get;set;}="";public decimal Total{get;set;}
    public List<OrderLineDisplayModel> Lines{get;set;}=[];
}
