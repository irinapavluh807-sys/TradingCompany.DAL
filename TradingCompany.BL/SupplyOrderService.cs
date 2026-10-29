using TradingCompany.DAL.Interfaces;
using TradingCompany.DTO.Models;

namespace TradingCompany.BL;

public sealed class BusinessRuleException(string message) : Exception(message);

public interface ISupplyOrderService
{
    IReadOnlyList<SupplyOrder> GetActiveOrders(int managerId);
    int Create(int managerId, int supplierId, DateTime expectedDate, string notes);
    void Update(int managerId, SupplyOrder order);
    int AddItem(int managerId, int orderId, int productId, int quantity);
}

// Authorization belongs here as well as in command availability in the UI.
public sealed class SupplyOrderService(
    IWarehouseManagerRepository managers, ISupplierRepository suppliers,
    IProductRepository products, ISupplyOrderRepository orders,
    ISupplyOrderItemRepository items) : ISupplyOrderService
{
    private void Authorize(int managerId)
    {
        if (managers.GetById(managerId) is null)
            throw new BusinessRuleException("Доступ дозволено лише завідувачу складу.");
    }

    public IReadOnlyList<SupplyOrder> GetActiveOrders(int managerId)
    {
        Authorize(managerId);
        return orders.GetActiveOrders().Where(o => o.ManagerId == managerId).ToList();
    }

    public int Create(int managerId, int supplierId, DateTime expectedDate, string notes)
    {
        Authorize(managerId);
        if (suppliers.GetById(supplierId) is not { IsActive: true })
            throw new BusinessRuleException("Оберіть активного постачальника.");
        if (expectedDate.Date < DateTime.Today)
            throw new BusinessRuleException("Дата доставки не може бути в минулому.");
        if ((notes ?? "").Length > 500)
            throw new BusinessRuleException("Примітки: максимум 500 символів.");
        return orders.Create(new SupplyOrder { ManagerId = managerId, SupplierId = supplierId,
            ExpectedDeliveryDate = expectedDate.Date, Notes = (notes ?? "").Trim() });
    }

    private SupplyOrder OwnedOrder(int managerId, int orderId)
    {
        Authorize(managerId);
        var order = orders.GetById(orderId);
        if (order is null || order.ManagerId != managerId)
            throw new BusinessRuleException("Замовлення недоступне.");
        return order;
    }

    public void Update(int managerId, SupplyOrder order)
    {
        var stored = OwnedOrder(managerId, order.Id);
        if (stored.Status is "Delivered" or "Cancelled")
            throw new BusinessRuleException("Завершене замовлення не можна редагувати.");
        if (order.Status is not ("Draft" or "Ordered" or "Shipped" or "Delivered" or "Cancelled"))
            throw new BusinessRuleException("Невідомий статус замовлення.");
        if (order.ExpectedDeliveryDate is null || order.ExpectedDeliveryDate.Value.Date < stored.OrderDate.Date)
            throw new BusinessRuleException("Дата доставки передує даті замовлення.");
        if ((order.Notes ?? "").Length > 500)
            throw new BusinessRuleException("Примітки: максимум 500 символів.");
        var updated = new SupplyOrder { Id = stored.Id, ManagerId = stored.ManagerId,
            SupplierId = stored.SupplierId, OrderDate = stored.OrderDate, Status = order.Status,
            ExpectedDeliveryDate = order.ExpectedDeliveryDate, Notes = (order.Notes ?? "").Trim() };
        if (!orders.Update(updated)) throw new BusinessRuleException("Замовлення вже видалено.");
    }

    public int AddItem(int managerId, int orderId, int productId, int quantity)
    {
        var order = OwnedOrder(managerId, orderId);
        if (order.Status != "Draft") throw new BusinessRuleException("Позиції можна додавати лише до чернетки.");
        var product = products.GetById(productId);
        if (product is null || product.SupplierId != order.SupplierId)
            throw new BusinessRuleException("Товар має належати постачальнику замовлення.");
        if (quantity <= 0) throw new BusinessRuleException("Кількість має бути додатною.");
        if (items.GetByOrderId(orderId).Any(i => i.ProductId == productId))
            throw new BusinessRuleException("Товар уже є в замовленні.");
        return items.Create(new SupplyOrderItem { OrderId = orderId, ProductId = productId,
            QuantityOrdered = quantity, UnitPrice = product.UnitPrice });
    }
}
