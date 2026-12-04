using AutoMapper;
using TradingCompany.DTO.Dtos;
using TradingCompany.DTO.Models;
using TradingCompany.Mvc.Models;
namespace TradingCompany.Mvc.Mapping;
public sealed class DtoToViewModelProfile:Profile
{
    public const string SupplierNamesKey="SupplierNames";
    public DtoToViewModelProfile()
    {
        CreateMap<Product,ProductDisplayModel>();
        CreateMap<OrderLineDetails,OrderLineDisplayModel>();
        CreateMap<OrderDetails,OrderDetailsPageModel>().ForMember(d=>d.Header,o=>o.MapFrom(s=>s.Order)).ForMember(d=>d.SupplierContact,o=>o.MapFrom(s=>s.Supplier.ContactName+" · "+s.Supplier.Phone+" · "+s.Supplier.Email));
        CreateMap<SupplyOrder,OrderDisplayModel>().ForMember(d=>d.SupplierName,o=>o.MapFrom((src,_,_,ctx)=>
            ((IReadOnlyDictionary<int,string>)ctx.Items[SupplierNamesKey]).GetValueOrDefault(src.SupplierId,"—")));
    }
}
