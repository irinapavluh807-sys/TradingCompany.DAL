using TradingCompany.ConsoleDemo.Commands;
using TradingCompany.DAL.Interfaces;

namespace TradingCompany.ConsoleDemo;

public sealed class ConsoleApplication(
    IWarehouseManagerRepository managers,
    ISupplierRepository suppliers,
    IProductRepository products,
    IWarehouseStockRepository stocks,
    ISupplyOrderRepository orders,
    ISupplyOrderItemRepository orderItems)
{
    public void Run()
    {
        Console.WriteLine("TradingCompany DAL demo");
        Console.WriteLine("Seeded users: manager1 .. manager25");
        var login = new ManagerLogin(managers);
        while (login.ReadManager() is { } manager)
        {
            var menu = new ConsoleMenu(new IMenuCommand[]
            {
                new ShowInventoryCommand(products),
                new CreateSupplyOrderCommand(manager, suppliers, products, orders, orderItems),
                new EditActiveOrdersCommand(orders, orderItems),
                new CrudDemoCommand(managers, suppliers, products, stocks, orders, orderItems)
            });
            menu.Run();
        }
    }
}
