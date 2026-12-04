using TradingCompany.DAL.Data;
using TradingCompany.DAL.Interfaces;
using TradingCompany.DTO.Models;
namespace TradingCompany.DAL.Repositories;

public sealed class OrderWorkflowRepository(SqlServerConnectionFactory factory) : IOrderWorkflowRepository
{
    public int Save(SupplyOrder order, IReadOnlyList<SupplyOrderItem> lines)
    {
        using var connection = factory.CreateConnection(); connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand(); command.Transaction = transaction;
        command.Parameters.AddWithValue("@manager", order.ManagerId);
        command.Parameters.AddWithValue("@supplier", order.SupplierId);
        command.Parameters.AddWithValue("@date", order.OrderDate);
        command.Parameters.AddWithValue("@expected", (object?)order.ExpectedDeliveryDate ?? DBNull.Value);
        command.Parameters.AddWithValue("@notes", order.Notes);
        command.Parameters.AddWithValue("@status", order.Status);
        var id = order.Id;
        if (id == 0)
        {
            command.CommandText = """
                INSERT INTO dbo.supply_orders(supplier_id,manager_id,status,order_date,expected_delivery_date,notes)
                VALUES(@supplier,@manager,'Draft',@date,@expected,@notes); SELECT CAST(SCOPE_IDENTITY() AS int);
                """;
            id = Convert.ToInt32(command.ExecuteScalar());
            command.Parameters.AddWithValue("@id", id);
        }
        else
        {
            command.Parameters.AddWithValue("@id", id);
            command.CommandText = """
                UPDATE dbo.supply_orders WITH (UPDLOCK) SET expected_delivery_date=@expected,notes=@notes
                WHERE id=@id AND manager_id=@manager AND supplier_id=@supplier AND status=@status AND status IN ('Draft','Ordered','Shipped');
                """;
            if (command.ExecuteNonQuery() != 1) throw new InvalidOperationException("Order changed. Reload before saving.");
        }
        if (order.Status == "Draft")
        {
            command.CommandText = "DELETE FROM dbo.supply_order_items WHERE order_id=@id"; command.ExecuteNonQuery();
            foreach (var line in lines)
            {
                command.Parameters.AddWithValue("@product", line.ProductId);
                command.Parameters.AddWithValue("@quantity", line.QuantityOrdered);
                command.Parameters.AddWithValue("@price", line.UnitPrice);
                command.CommandText = """
                    INSERT INTO dbo.supply_order_items(order_id,product_id,quantity_ordered,unit_price)
                    SELECT @id,id,@quantity,@price FROM dbo.products WHERE id=@product AND supplier_id=@supplier;
                    """;
                if (command.ExecuteNonQuery() != 1) throw new InvalidOperationException("Product changed. Reload before saving.");
                command.Parameters.RemoveAt("@product"); command.Parameters.RemoveAt("@quantity"); command.Parameters.RemoveAt("@price");
            }
        }
        transaction.Commit(); return id;
    }
    public bool ChangeStatus(int orderId, int managerId, string expectedStatus, string status)
    {
        using var connection = factory.CreateConnection(); connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE dbo.supply_orders SET status=@new WHERE id=@id AND manager_id=@manager AND status=@old";
        command.Parameters.AddWithValue("@id", orderId); command.Parameters.AddWithValue("@manager", managerId);
        command.Parameters.AddWithValue("@new", status); command.Parameters.AddWithValue("@old", expectedStatus);
        return command.ExecuteNonQuery() == 1;
    }
}
