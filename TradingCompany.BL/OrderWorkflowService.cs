using TradingCompany.DAL.Interfaces;
using TradingCompany.DTO.Models;
using TradingCompany.DTO.Dtos;
namespace TradingCompany.BL;

public interface IOrderWorkflowService
{
    IReadOnlyList<Supplier> Suppliers();
    IReadOnlyList<Product> Products(int supplierId);
    OrderDetails Details(int id);
    Task<OrderDetails?> DetailsAsync(int id, CancellationToken cancellationToken = default);
    int Save(int id, int supplierId, DateTime date, string notes, IReadOnlyList<OrderLineRequest> lines);
    void ChangeStatus(int id, string status);
}
public sealed class OrderWorkflowService(ManagerAccess access, IWarehouseManagerRepository managers,
    ISupplierRepository suppliers, IProductRepository products, ISupplyOrderRepository orders,
    ISupplyOrderItemRepository items, IOrderWorkflowRepository persistence) : IOrderWorkflowService
{
    public IReadOnlyList<Supplier> Suppliers() { access.RequireManager(); return suppliers.GetAll(); }
    public IReadOnlyList<Product> Products(int supplierId) { access.RequireManager(); return products.GetAll().Where(p => p.SupplierId == supplierId).ToList(); }
    private SupplyOrder Owned(int id)
    {
        var manager = access.RequireManager(); var order = orders.GetById(id);
        if (order is null || order.ManagerId != manager) throw new BusinessRuleException("Замовлення недоступне.");
        return order;
    }
    public OrderDetails Details(int id)
    {
        var order = Owned(id);
        return Describe(order);
    }
    public async Task<OrderDetails?> DetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        var manager = access.RequireManager();
        var order = await orders.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (order is null || order.ManagerId != manager) return null;
        cancellationToken.ThrowIfCancellationRequested();
        return Describe(order);
    }
    private OrderDetails Describe(SupplyOrder order)
    {
        var supplier = suppliers.GetById(order.SupplierId) ?? throw new BusinessRuleException("Постачальника не знайдено.");
        var catalog = products.GetAll().ToDictionary(p => p.Id);
        return new(order, supplier, managers.GetById(order.ManagerId)?.FullName ?? "", items.GetByOrderId(order.Id).Select(i =>
            new OrderLineDetails(i.ProductId, catalog.GetValueOrDefault(i.ProductId)?.Sku ?? "", catalog.GetValueOrDefault(i.ProductId)?.Name ?? $"Товар №{i.ProductId}", i.QuantityOrdered, i.UnitPrice)).ToList());
    }
    public int Save(int id, int supplierId, DateTime date, string notes, IReadOnlyList<OrderLineRequest> lines)
    {
        var manager = access.RequireManager();
        var order = id == 0 ? new SupplyOrder { ManagerId = manager, SupplierId = supplierId } : Owned(id);
        if (order.Status is "Delivered" or "Cancelled") throw new BusinessRuleException("Завершене замовлення доступне лише для перегляду.");
        if (order.SupplierId != supplierId) throw new BusinessRuleException("Постачальника збереженого замовлення змінити не можна.");
        if (suppliers.GetById(supplierId) is not { IsActive: true } && id == 0) throw new BusinessRuleException("Оберіть активного постачальника.");
        if (date.Date < (id == 0 ? DateTime.Today : order.OrderDate.Date)) throw new BusinessRuleException("Перевірте дату доставки.");
        if (notes.Length > 500) throw new BusinessRuleException("Примітки: максимум 500 символів.");
        if (lines.Count == 0) throw new BusinessRuleException("Додайте хоча б один товар до замовлення.");
        if (lines.Any(l => l.Quantity <= 0) || lines.Select(l => l.ProductId).Distinct().Count() != lines.Count)
            throw new BusinessRuleException("Перевірте кількість товарів і приберіть дублікати.");
        var catalog = products.GetAll().ToDictionary(p => p.Id);
        var previous = id == 0 ? new Dictionary<int, SupplyOrderItem>() : items.GetByOrderId(id).ToDictionary(i => i.ProductId);
        var savedLines = new List<SupplyOrderItem>();
        foreach (var line in lines)
        {
            if (!catalog.TryGetValue(line.ProductId, out var product) || product.SupplierId != supplierId)
                throw new BusinessRuleException("Усі товари мають належати обраному постачальнику.");
            savedLines.Add(new() { ProductId = product.Id, QuantityOrdered = line.Quantity, UnitPrice = previous.GetValueOrDefault(product.Id)?.UnitPrice ?? product.UnitPrice });
        }
        if (order.Status != "Draft" && (previous.Count != lines.Count || lines.Any(l => !previous.TryGetValue(l.ProductId, out var p) || p.QuantityOrdered != l.Quantity)))
            throw new BusinessRuleException("Склад товарів можна змінювати лише у чернетці.");
        var updated = new SupplyOrder { Id = order.Id, ManagerId = order.ManagerId, SupplierId = order.SupplierId,
            OrderDate = order.OrderDate, Status = order.Status, ExpectedDeliveryDate = date.Date, Notes = notes.Trim() };
        return persistence.Save(updated, savedLines);
    }
    public void ChangeStatus(int id, string status)
    {
        var order = Owned(id);
        var allowed = order.Status switch {
            "Draft" => new[] { "Ordered", "Cancelled" }, "Ordered" => new[] { "Shipped", "Delivered", "Cancelled" },
            "Shipped" => new[] { "Delivered", "Cancelled" }, _ => Array.Empty<string>() };
        if (!allowed.Contains(status)) throw new BusinessRuleException("Ця зміна статусу недоступна. Оновіть список замовлень.");
        if (status == "Ordered" && items.GetByOrderId(id).Count == 0) throw new BusinessRuleException("Порожнє замовлення не можна передати постачальнику. Спочатку додайте товари.");
        if (!persistence.ChangeStatus(id, order.ManagerId, order.Status, status)) throw new BusinessRuleException("Статус уже змінився. Оновіть замовлення.");
    }
}
