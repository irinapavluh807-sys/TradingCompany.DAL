using System.Text;
using TradingCompany.ConsoleDemo;
using TradingCompany.DAL.Data;
using TradingCompany.DAL.Repositories;

Console.OutputEncoding = Encoding.UTF8;

var connectionString = Environment.GetEnvironmentVariable("TRADING_COMPANY_SQLSERVER")
    ?? "Server=(localdb)\\MSSQLLocalDB;Initial Catalog=TradingCompanyDalDemo;Integrated Security=True;TrustServerCertificate=True;";
var connectionFactory = new SqlServerConnectionFactory(connectionString);
new DatabaseInitializer(connectionFactory).Initialize();

new ConsoleApplication(
    new WarehouseManagerRepository(connectionFactory),
    new SupplierRepository(connectionFactory),
    new ProductRepository(connectionFactory),
    new WarehouseStockRepository(connectionFactory),
    new SupplyOrderRepository(connectionFactory),
    new SupplyOrderItemRepository(connectionFactory)).Run();
