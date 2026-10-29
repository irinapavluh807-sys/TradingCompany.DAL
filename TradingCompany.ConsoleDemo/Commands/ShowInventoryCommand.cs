using TradingCompany.DAL.Interfaces;
using static TradingCompany.ConsoleDemo.ConsoleInput;

namespace TradingCompany.ConsoleDemo.Commands;

public sealed class ShowInventoryCommand(IProductRepository products) : IMenuCommand
{
    public string Key => "1";

    public string Description => "Show products and warehouse stock";

    public void Execute()
    {
        Console.Write("Search term (empty for all): ");
        var search = Console.ReadLine();
        var sortBy = ReadInventorySortField();

        Console.Write("Descending sort? y/N: ");
        var descending = string.Equals(Console.ReadLine(), "y", StringComparison.OrdinalIgnoreCase);

        var items = products.SearchInventory(search, sortBy, descending);
        Console.WriteLine();
        Console.WriteLine($"{"ID",3} {"SKU",-10} {"Product",-25} {"Supplier",-22} {"Stock",7} {"Reserved",8} {"Avail",7} {"Price",10}");
        Console.WriteLine(new string('-', 99));

        foreach (var item in items)
        {
            Console.WriteLine(
                $"{item.ProductId,3} {item.Sku,-10} {Trim(item.ProductName, 25),-25} {Trim(item.SupplierName, 22),-22} " +
                $"{item.QuantityOnHand,7} {item.ReservedQuantity,8} {item.AvailableQuantity,7} {item.UnitPrice,10:0.00}");
        }

        Console.WriteLine($"{items.Count} product(s) shown.");
    }
}
