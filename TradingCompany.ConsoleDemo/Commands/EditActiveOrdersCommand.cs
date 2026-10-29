using System.Globalization;
using TradingCompany.DAL.Interfaces;
using static TradingCompany.ConsoleDemo.ConsoleInput;

namespace TradingCompany.ConsoleDemo.Commands;

public sealed class EditActiveOrdersCommand(
    ISupplyOrderRepository orders,
    ISupplyOrderItemRepository orderItems) : IMenuCommand
{
    public string Key => "3";

    public string Description => "View/edit active supply orders";

    public void Execute()
    {
        var activeOrders = orders.GetActiveOrders();
        Console.WriteLine();
        Console.WriteLine($"{"ID",3} {"Supplier",8} {"Manager",7} {"Status",-10} {"Expected",-12} Notes");
        Console.WriteLine(new string('-', 75));

        foreach (var order in activeOrders)
        {
            Console.WriteLine(
                $"{order.Id,3} {order.SupplierId,8} {order.ManagerId,7} {order.Status,-10} " +
                $"{order.ExpectedDeliveryDate:yyyy-MM-dd} {order.Notes}");
        }

        if (activeOrders.Count == 0)
        {
            Console.WriteLine("There are no active orders.");
            return;
        }

        var orderId = ReadRequiredInt("Order id to edit (0 to cancel): ");
        if (orderId == 0)
        {
            return;
        }

        var selected = orders.GetById(orderId);
        if (selected is null)
        {
            Console.WriteLine("Order was not found.");
            return;
        }

        Console.WriteLine("Items:");
        foreach (var item in orderItems.GetByOrderId(selected.Id))
        {
            Console.WriteLine($"  Item #{item.Id}: product {item.ProductId}, qty {item.QuantityOrdered}, price {item.UnitPrice:0.00}");
        }

        Console.Write("New status (Draft/Ordered/Shipped/Delivered/Cancelled, empty keeps current): ");
        var status = Console.ReadLine();
        if (!string.IsNullOrWhiteSpace(status))
        {
            selected.Status = status.Trim();
        }

        Console.Write("New notes (empty keeps current): ");
        var notes = Console.ReadLine();
        if (!string.IsNullOrWhiteSpace(notes))
        {
            selected.Notes = notes.Trim();
        }

        Console.Write("Expected delivery date yyyy-MM-dd (empty keeps current): ");
        var dateText = Console.ReadLine();
        if (DateTime.TryParseExact(dateText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsedDate))
        {
            selected.ExpectedDeliveryDate = parsedDate;
        }

        try
        {
            Console.WriteLine(orders.Update(selected) ? "Order updated." : "Order was not updated.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Could not update order: {ex.Message}");
        }
    }
}
