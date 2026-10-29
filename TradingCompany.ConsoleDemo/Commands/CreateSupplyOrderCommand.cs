using TradingCompany.DAL.Interfaces;
using TradingCompany.DTO.Models;
using static TradingCompany.ConsoleDemo.ConsoleInput;

namespace TradingCompany.ConsoleDemo.Commands;

public sealed class CreateSupplyOrderCommand(
    WarehouseManager manager,
    ISupplierRepository suppliers,
    IProductRepository products,
    ISupplyOrderRepository orders,
    ISupplyOrderItemRepository orderItems) : IMenuCommand
{
    public string Key => "2";

    public string Description => "Create a supply order";

    public void Execute()
    {
        Console.WriteLine();
        Console.WriteLine("Suppliers:");
        foreach (var supplier in suppliers.GetAll())
        {
            Console.WriteLine($"{supplier.Id,3}. {supplier.Name}");
        }

        var supplierId = ReadRequiredInt("Supplier id: ");
        var supplierExists = suppliers.GetById(supplierId) is not null;
        if (!supplierExists)
        {
            Console.WriteLine("Supplier was not found.");
            return;
        }

        var order = new SupplyOrder
        {
            SupplierId = supplierId,
            ManagerId = manager.Id,
            Status = "Draft",
            OrderDate = DateTime.UtcNow,
            ExpectedDeliveryDate = DateTime.UtcNow.AddDays(7),
            Notes = "Created from console DAL demo"
        };
        order.Id = orders.Create(order);

        Console.WriteLine($"Order #{order.Id} created. Add products for this supplier.");
        var supplierProducts = products.GetAll().Where(product => product.SupplierId == supplierId).ToList();
        foreach (var product in supplierProducts)
        {
            Console.WriteLine($"{product.Id,3}. {product.Sku,-10} {product.Name,-25} {product.UnitPrice,8:0.00}");
        }

        while (supplierProducts.Count > 0)
        {
            var productId = ReadRequiredInt("Product id (0 to finish): ");
            if (productId == 0)
            {
                break;
            }

            var product = supplierProducts.FirstOrDefault(item => item.Id == productId);
            if (product is null)
            {
                Console.WriteLine("Choose a product that belongs to the selected supplier.");
                continue;
            }

            var quantity = ReadRequiredInt("Quantity: ");
            if (quantity <= 0)
            {
                Console.WriteLine("Quantity must be positive.");
                continue;
            }

            try
            {
                orderItems.Create(new SupplyOrderItem
                {
                    OrderId = order.Id,
                    ProductId = product.Id,
                    QuantityOrdered = quantity,
                    UnitPrice = product.UnitPrice
                });
                Console.WriteLine("Order item added.");
            }
            catch (InvalidOperationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Could not add item: {ex.Message}");
            }
        }
    }
}
