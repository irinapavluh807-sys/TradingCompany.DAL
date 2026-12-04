# TradingCompany DAL

This folder contains the database artifacts required for the warehouse manager variant.

The solution contains four projects:

- `TradingCompany.DTO`: shared models and inventory query DTOs, without database dependencies.
- `TradingCompany.DAL`: ADO.NET repositories, interfaces, connection factory, and SQL scripts; references DTO.
- `TradingCompany.ConsoleDemo`: interactive console application; references DAL and DTO. `ConsoleApplication` coordinates login, `ConsoleMenu` displays and dispatches commands, and each menu action has its own class implementing `IMenuCommand`.
- `TradingCompany.DAL.Tests`: NUnit integration tests for all six repositories; references DAL and DTO.

The console preserves manager login, inventory search and sorting, order creation and editing, and the CRUD demonstration.

- `database-diagram.svg` is the image diagram with all tables, columns, types and relationships.
- `database-diagram.mmd` is the Mermaid ER source for the same schema.

The executable project creates a SQL Server LocalDB database from embedded SQL scripts:

```powershell
dotnet run --project .\TradingCompany.ConsoleDemo\TradingCompany.ConsoleDemo.csproj
```

Default connection string:

```text
Server=(localdb)\MSSQLLocalDB;Initial Catalog=TradingCompanyDalDemo;Integrated Security=True;TrustServerCertificate=True;
```

To use another SQL Server instance, set `TRADING_COMPANY_SQLSERVER` before running the console app.

Run all DAL tests with:

```powershell
dotnet test .\TradingCompany.DAL.sln
```

Tests use NUnit (`[TestFixture]`, `[Test]`, `Assert.That`) and NUnit3TestAdapter for Visual Studio Test Explorer. The base fixture creates a unique database in `[SetUp]` and deletes only that test database in `[TearDown]`, including when a test fails. Test databases are independent of the console database; SQL Server must be available to run these integration tests.

By default tests use `(localdb)\MSSQLLocalDB`. If that instance is stopped, start it with `sqllocaldb start MSSQLLocalDB`. To use another SQL Server, set `TRADING_COMPANY_TEST_SQLSERVER`; tests replace its database name with a unique test database name, so the account needs permission to create and drop databases.

The WPF application and its architecture, demo credentials, requirements mapping and verification are documented in [WPF_PART2_UA.md](WPF_PART2_UA.md).

The ASP.NET Core MVC application, IW3 requirements mapping and launch instructions are in [MVC_PART3_UA.md](MVC_PART3_UA.md).
