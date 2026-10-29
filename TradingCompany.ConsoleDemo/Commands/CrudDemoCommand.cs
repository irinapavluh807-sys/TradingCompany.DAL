using TradingCompany.DAL.Interfaces;
using TradingCompany.DTO.Models;

namespace TradingCompany.ConsoleDemo.Commands;

public sealed class CrudDemoCommand(
    IWarehouseManagerRepository managers,
    ISupplierRepository suppliers,
    IProductRepository products,
    IWarehouseStockRepository stocks,
    ISupplyOrderRepository orders,
    ISupplyOrderItemRepository orderItems) : IMenuCommand
{
    public string Key => "4";

    public string Description => "Run automatic CRUD demo for all entities";

    public void Execute()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];

        var managerId = managers.Create(new WarehouseManager
        {
            Username = $"demo_manager_{suffix}",
            PasswordHash = "demo-password-hash",
            FullName = "Demo Manager",
            Email = $"demo_manager_{suffix}@trading.local",
            CreatedAt = DateTime.UtcNow
        });

        var supplierId = suppliers.Create(new Supplier
        {
            Name = $"Demo Supplier {suffix}",
            ContactName = "Demo Contact",
            Phone = "+380501119999",
            Email = $"demo_supplier_{suffix}@trading.local",
            Address = "Demo address",
            IsActive = true
        });

        var productId = products.Create(new Product
        {
            SupplierId = supplierId,
            Sku = $"DEMO-{suffix}",
            Name = "Demo Product",
            Description = "Created during automatic CRUD demo",
            UnitPrice = 99.99m,
            UnitOfMeasure = "piece",
            MinimumStockLevel = 10
        });

        var stockId = stocks.Create(new WarehouseStock
        {
            ProductId = productId,
            QuantityOnHand = 50,
            ReservedQuantity = 5,
            UpdatedAt = DateTime.UtcNow
        });

        var orderId = orders.Create(new SupplyOrder
        {
            SupplierId = supplierId,
            ManagerId = managerId,
            Status = "Draft",
            OrderDate = DateTime.UtcNow,
            ExpectedDeliveryDate = DateTime.UtcNow.AddDays(5),
            Notes = "CRUD demo order"
        });

        var itemId = orderItems.Create(new SupplyOrderItem
        {
            OrderId = orderId,
            ProductId = productId,
            QuantityOrdered = 12,
            UnitPrice = 99.99m
        });

        Console.WriteLine("Created manager, supplier, product, stock row, order and order item.");

        var manager = managers.GetById(managerId)!;
        manager.FullName = "Updated Demo Manager";
        managers.Update(manager);

        var supplier = suppliers.GetById(supplierId)!;
        supplier.Address = "Updated demo address";
        suppliers.Update(supplier);

        var product = products.GetById(productId)!;
        product.UnitPrice = 109.50m;
        products.Update(product);

        var stock = stocks.GetById(stockId)!;
        stock.QuantityOnHand = 60;
        stocks.Update(stock);

        var order = orders.GetById(orderId)!;
        order.Status = "Ordered";
        orders.Update(order);

        var item = orderItems.GetById(itemId)!;
        item.QuantityOrdered = 15;
        orderItems.Update(item);

        Console.WriteLine("Read and updated all six entities.");

        orderItems.Delete(itemId);
        orders.Delete(orderId);
        stocks.Delete(stockId);
        products.Delete(productId);
        suppliers.Delete(supplierId);
        managers.Delete(managerId);

        Console.WriteLine("Deleted demo records in FK-safe order.");
    }
}
