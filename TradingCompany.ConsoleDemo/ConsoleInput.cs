using System.Globalization;
using TradingCompany.DTO.Dtos;

namespace TradingCompany.ConsoleDemo;

public static class ConsoleInput
{
    public static InventorySortField ReadInventorySortField()
    {
        Console.WriteLine("Sort by: 1 - SKU, 2 - Name, 3 - Supplier, 4 - Stock, 5 - Price");
        Console.Write("Choose sort field: ");

        return Console.ReadLine() switch
        {
            "1" => InventorySortField.Sku,
            "3" => InventorySortField.SupplierName,
            "4" => InventorySortField.QuantityOnHand,
            "5" => InventorySortField.UnitPrice,
            _ => InventorySortField.Name
        };
    }

    public static int ReadRequiredInt(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            var input = Console.ReadLine() ?? throw new EndOfStreamException("Console input ended.");
            if (int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            {
                return value;
            }

            Console.WriteLine("Enter a valid integer.");
        }
    }

    public static string Trim(string value, int maxLength)
    {
        return value.Length <= maxLength ? value : value[..(maxLength - 3)] + "...";
    }
}
