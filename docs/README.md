# TradingCompany DAL

The solution contains a SQL Server data access layer, its integration tests, and a console CRUD example. Business workflows, login, stock calculations, automatic model values, and business validation are not part of the DAL.

Repositories provide CRUD and parameterized queries. `GetByStatus(string status)` filters by the caller's supplied status without defining which orders are active. Models and inventory DTOs contain stored values only. Callers supply dates, statuses, and supplier activity explicitly.

The schema retains primary keys, foreign keys, uniqueness, and required columns. Business CHECK constraints for prices, quantities, reservations, and order statuses have been removed. Running `DatabaseInitializer.Initialize()` also removes these named constraints and the supplier activity default from databases created by earlier versions, without deleting existing records. Validation belongs to the calling application.

This folder contains the database diagrams:

- `database-diagram.svg` is the image diagram with all tables, columns, types and relationships.
- `database-diagram.mmd` is the Mermaid ER source for the same schema.

The executable project creates a SQL Server LocalDB database from embedded SQL scripts and opens an interactive menu. Option 1 reads and displays records from all six tables. Option 2 demonstrates Create / Read / Update / Delete for each of the six entities using temporary sample records, prints the results, and deletes the sample records. Option 0 exits. The menu demonstrates DAL operations without implementing role workflows:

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
