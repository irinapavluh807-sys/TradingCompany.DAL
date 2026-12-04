using TradingCompany.DTO.Models;
namespace TradingCompany.DTO.Dtos;

public sealed record OrderLineRequest(int ProductId, int Quantity);
public sealed record OrderLineDetails(int ProductId, string Sku, string Name, int Quantity, decimal UnitPrice)
{
    public decimal Total => Quantity * UnitPrice;
}
public sealed record OrderDetails(SupplyOrder Order, Supplier Supplier, string ManagerName, IReadOnlyList<OrderLineDetails> Lines)
{
    public decimal Total => Lines.Sum(line => line.Total);
}
