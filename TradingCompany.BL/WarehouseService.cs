using TradingCompany.DAL.Interfaces;
using TradingCompany.DTO.Models;
using TradingCompany.DTO.Dtos;
namespace TradingCompany.BL;
public interface IWarehouseService
{
    IReadOnlyList<InventoryItem> Inventory(string search, InventorySortField sort, bool descending);
    IReadOnlyList<Supplier> Suppliers();
    IReadOnlyList<Product> Products(int supplierId);
    IReadOnlyList<SupplyOrder> Orders(bool activeOnly);
    IReadOnlyList<SupplyOrderItem> Items(int orderId);
    int CreateOrder(int supplierId, DateTime date, string notes);
    void SaveOrder(SupplyOrder order);
    int AddItem(int orderId, int productId, int quantity);
    void RemoveItem(int orderId, int itemId);
    void DeleteOrder(int orderId);
}
public sealed class WarehouseService(ManagerAccess access, ISupplyOrderService service,
    IProductRepository products, ISupplierRepository suppliers, ISupplyOrderRepository orders,
    ISupplyOrderItemRepository items) : IWarehouseService
{
    public IReadOnlyList<InventoryItem> Inventory(string search, InventorySortField sort, bool descending)
    {
        access.RequireManager();
        if (search.Length > 150 || !Enum.IsDefined(sort)) throw new BusinessRuleException("Некоректні параметри пошуку.");
        return products.SearchInventory(search.Trim(), sort, descending);
    }
    public IReadOnlyList<Supplier> Suppliers() { access.RequireManager(); return suppliers.GetAll(); }
    public IReadOnlyList<Product> Products(int supplierId) { access.RequireManager(); return products.GetAll().Where(p => p.SupplierId == supplierId).ToList(); }
    public IReadOnlyList<SupplyOrder> Orders(bool activeOnly)
    {
        var id = access.RequireManager();
        return (activeOnly ? orders.GetActiveOrders() : orders.GetAll()).Where(o => o.ManagerId == id).OrderByDescending(o => o.Id).ToList();
    }
    private SupplyOrder Owned(int id)
    {
        var manager = access.RequireManager();
        var order = orders.GetById(id);
        if (order is null || order.ManagerId != manager) throw new BusinessRuleException("Замовлення недоступне.");
        return order;
    }
    public IReadOnlyList<SupplyOrderItem> Items(int orderId) { Owned(orderId); return items.GetByOrderId(orderId); }
    public int CreateOrder(int supplierId, DateTime date, string notes) => service.Create(access.RequireManager(), supplierId, date, notes);
    public void SaveOrder(SupplyOrder order) => service.Update(access.RequireManager(), order);
    public int AddItem(int orderId, int productId, int quantity) => service.AddItem(access.RequireManager(), orderId, productId, quantity);
    public void RemoveItem(int orderId, int itemId)
    {
        if (Owned(orderId).Status != "Draft") throw new BusinessRuleException("Змінювати позиції можна лише в чернетці.");
        if (items.GetById(itemId)?.OrderId != orderId) throw new BusinessRuleException("Позиція недоступна.");
        if (!items.Delete(itemId)) throw new BusinessRuleException("Позицію вже видалено.");
    }
    public void DeleteOrder(int orderId)
    {
        if (Owned(orderId).Status != "Draft") throw new BusinessRuleException("Видалити можна лише чернетку.");
        if (!orders.Delete(orderId)) throw new BusinessRuleException("Замовлення вже видалено.");
    }
}
