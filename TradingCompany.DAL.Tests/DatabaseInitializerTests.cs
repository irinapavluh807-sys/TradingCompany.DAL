using TradingCompany.DAL.Data;

namespace TradingCompany.DAL.Tests;

public sealed class DatabaseInitializerTests : RepositoryTestBase
{
    [Fact]
    public void Initialize_RemovesLegacyBusinessConstraints_AndPreservesData()
    {
        using var connection = ConnectionFactory.CreateConnection();
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            ALTER TABLE dbo.products ADD CONSTRAINT CK_products_unit_price CHECK (unit_price >= 0);
            ALTER TABLE dbo.products ADD CONSTRAINT CK_products_minimum_stock_level CHECK (minimum_stock_level >= 0);
            ALTER TABLE dbo.warehouse_stocks ADD CONSTRAINT CK_warehouse_stocks_quantity CHECK (quantity_on_hand >= 0);
            ALTER TABLE dbo.warehouse_stocks ADD CONSTRAINT CK_warehouse_stocks_reserved CHECK (reserved_quantity >= 0 AND reserved_quantity <= quantity_on_hand);
            ALTER TABLE dbo.supply_orders ADD CONSTRAINT CK_supply_orders_status CHECK (status IN (N'Draft', N'Ordered', N'Shipped', N'Delivered', N'Cancelled'));
            ALTER TABLE dbo.supply_order_items ADD CONSTRAINT CK_supply_order_items_quantity CHECK (quantity_ordered > 0);
            ALTER TABLE dbo.supply_order_items ADD CONSTRAINT CK_supply_order_items_unit_price CHECK (unit_price >= 0);
            ALTER TABLE dbo.suppliers ADD CONSTRAINT DF_suppliers_is_active DEFAULT (1) FOR is_active;
            UPDATE dbo.products SET name = N'Preserved product' WHERE id = 1;
            """;
        command.ExecuteNonQuery();

        var initializer = new DatabaseInitializer(ConnectionFactory);
        initializer.Initialize();
        initializer.Initialize();

        command.CommandText = "SELECT COUNT(*) FROM sys.check_constraints WHERE parent_object_id IN (OBJECT_ID(N'dbo.products'), OBJECT_ID(N'dbo.warehouse_stocks'), OBJECT_ID(N'dbo.supply_orders'), OBJECT_ID(N'dbo.supply_order_items'));";
        Assert.Equal(0, Convert.ToInt32(command.ExecuteScalar()));
        command.CommandText = "SELECT OBJECT_ID(N'dbo.DF_suppliers_is_active', N'D');";
        Assert.Equal(DBNull.Value, command.ExecuteScalar());
        command.CommandText = "SELECT name FROM dbo.products WHERE id = 1;";
        Assert.Equal("Preserved product", command.ExecuteScalar());
    }
}
