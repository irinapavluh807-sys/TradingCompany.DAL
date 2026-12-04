using TradingCompany.DTO.Models;
namespace TradingCompany.ViewModels;
public sealed record OrderSummary(SupplyOrder Order, string SupplierName)
{
    public int Id => Order.Id;
    public string StatusName => OrderStatusOption.NameFor(Order.Status);
    public DateTime OrderDate => Order.OrderDate;
    public DateTime? ExpectedDeliveryDate => Order.ExpectedDeliveryDate;
    public string Notes => Order.Notes;
}
