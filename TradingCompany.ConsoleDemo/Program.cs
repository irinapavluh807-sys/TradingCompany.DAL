using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using TradingCompany.DAL.Data;
using TradingCompany.DAL.Interfaces;
using TradingCompany.DAL.Models;
using TradingCompany.DAL.Repositories;

Console.OutputEncoding = Encoding.UTF8;

var connectionString = Environment.GetEnvironmentVariable("TRADING_COMPANY_SQLSERVER")
    ?? "Server=(localdb)\\MSSQLLocalDB;Initial Catalog=TradingCompanyDalDemo;Integrated Security=True;TrustServerCertificate=True;";
var connectionFactory = new SqlServerConnectionFactory(connectionString);
new DatabaseInitializer(connectionFactory).Initialize();

var managers = new WarehouseManagerRepository(connectionFactory);
var suppliers = new SupplierRepository(connectionFactory);
var products = new ProductRepository(connectionFactory);
var stocks = new WarehouseStockRepository(connectionFactory);
var orders = new SupplyOrderRepository(connectionFactory);
var orderItems = new SupplyOrderItemRepository(connectionFactory);

Console.WriteLine("TradingCompany DAL CRUD demo");
while (true)
{
    Console.WriteLine();
    Console.WriteLine("1. Read records from all tables");
    Console.WriteLine("2. Demonstrate Create / Read / Update / Delete for all six entities");
    Console.WriteLine("0. Exit");
    Console.Write("Choose: ");
    var choice = Console.ReadLine();
    if (choice is null or "0")
    {
        break;
    }

    try
    {
        switch (choice)
        {
            case "1":
                ShowRecords("warehouse_managers", managers);
                ShowRecords("suppliers", suppliers);
                ShowRecords("products", products);
                ShowRecords("warehouse_stocks", stocks);
                ShowRecords("supply_orders", orders);
                ShowRecords("supply_order_items", orderItems);
                break;
            case "2":
                RunCrudDemo(managers, suppliers, products, stocks, orders, orderItems);
                break;
            default:
                Console.WriteLine("Unknown menu item.");
                break;
        }
    }
    catch (SqlException ex)
    {
        Console.WriteLine($"Database error: {ex.Message}");
    }
}

static void ShowRecords<T>(string tableName, ICrudRepository<T> repository)
{
    var records = repository.GetAll();
    Console.WriteLine($"{tableName}: {records.Count} record(s)");
    foreach (var record in records)
    {
        Console.WriteLine(JsonSerializer.Serialize(record));
    }
}

static void ReadAndUpdate<T>(ICrudRepository<T> repository, int id, Action<T> change) where T : class
{
    var entity = repository.GetById(id)
        ?? throw new InvalidOperationException($"{typeof(T).Name} #{id} was not found.");
    Console.WriteLine($"Read {typeof(T).Name}: {JsonSerializer.Serialize(entity)}");
    change(entity);
    if (!repository.Update(entity))
    {
        throw new InvalidOperationException($"{typeof(T).Name} #{id} was not updated.");
    }

    Console.WriteLine($"Updated {typeof(T).Name}: {JsonSerializer.Serialize(repository.GetById(id))}");
}

static void DeleteRecord<T>(ICrudRepository<T> repository, int id) where T : class
{
    if (!repository.Delete(id) || repository.GetById(id) is not null)
    {
        throw new InvalidOperationException($"{typeof(T).Name} #{id} was not deleted.");
    }

    Console.WriteLine($"Deleted {typeof(T).Name} #{id}; GetById returned null.");
}

static void RunCrudDemo(
    WarehouseManagerRepository managers,
    SupplierRepository suppliers,
    ProductRepository products,
    WarehouseStockRepository stocks,
    SupplyOrderRepository orders,
    SupplyOrderItemRepository orderItems)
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

    ReadAndUpdate(managers, managerId, entity => entity.FullName = "Updated Demo Manager");
    ReadAndUpdate(suppliers, supplierId, entity => entity.Address = "Updated demo address");
    ReadAndUpdate(products, productId, entity => entity.UnitPrice = 109.50m);
    ReadAndUpdate(stocks, stockId, entity => entity.QuantityOnHand = 60);
    ReadAndUpdate(orders, orderId, entity => entity.Notes = "Updated CRUD demo order");
    ReadAndUpdate(orderItems, itemId, entity => entity.QuantityOrdered = 15);

    DeleteRecord(orderItems, itemId);
    DeleteRecord(orders, orderId);
    DeleteRecord(stocks, stockId);
    DeleteRecord(products, productId);
    DeleteRecord(suppliers, supplierId);
    DeleteRecord(managers, managerId);

    Console.WriteLine("Deleted demo records in FK-safe order.");
}
