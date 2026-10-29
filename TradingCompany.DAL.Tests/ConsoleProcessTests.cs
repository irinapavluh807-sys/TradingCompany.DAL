using System.Diagnostics;
using System.Text;
using TradingCompany.DAL.Repositories;

namespace TradingCompany.DAL.Tests;

[TestFixture]
public sealed class ConsoleProcessTests : RepositoryTestBase
{
    private async Task<string> RunConsole(params string[] lines)
    {
        var config = Directory.GetParent(TestContext.CurrentContext.TestDirectory)!.Name;
        var root = Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", ".."));
        var assembly = Path.Combine(root, "TradingCompany.ConsoleDemo", "bin", config, "net8.0", "TradingCompany.ConsoleDemo.dll");
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = Path.GetTempPath(),
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
            UseShellExecute = false, CreateNoWindow = true
        };
        start.ArgumentList.Add(assembly);
        start.Environment["TRADING_COMPANY_SQLSERVER"] = ConnectionFactory.ConnectionString;
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        foreach (var line in lines) await process.StandardInput.WriteLineAsync(line);
        process.StandardInput.Close();
        try { await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(30)); }
        catch (TimeoutException) { process.Kill(true); throw; }
        var text = await output;
        Assert.That(process.ExitCode, Is.Zero, text + await error);
        Assert.That(await error, Is.Empty);
        TestContext.WriteLine(text);
        return text;
    }

    [Test]
    public async Task Executable_StartsFromAnotherDirectory_SearchesSortsAndRunsAllCrud()
    {
        var output = await RunConsole("missing-user", "manager1", "unknown", "1", "Sunflower", "5", "y", "4", "0", "");
        Assert.That(output, Does.Contain("Manager was not found"));
        Assert.That(output, Does.Contain("Unknown menu item"));
        Assert.That(output, Does.Contain("Sunflower Oil"));
        Assert.That(output, Does.Contain("Read and updated all six entities"));
        Assert.That(output, Does.Contain("Deleted demo records in FK-safe order"));
        Assert.That(new WarehouseManagerRepository(ConnectionFactory).GetAll().Count, Is.EqualTo(25));
        Assert.That(new ProductRepository(ConnectionFactory).GetAll().Count, Is.EqualTo(25));
    }

    [Test]
    public async Task Executable_CreatesOrderWithItemThenEditsAndPersistsIt()
    {
        var orders = new SupplyOrderRepository(ConnectionFactory);
        var previousId = orders.GetAll().Max(o => o.Id);
        var output = await RunConsole("manager1", "2", "1", "1", "3", "0", "0", "");
        Assert.That(output, Does.Contain("Order item added"));
        var created = orders.GetAll().Single(o => o.Id > previousId);
        Assert.That(created.ManagerId, Is.EqualTo(1));
        Assert.That(new SupplyOrderItemRepository(ConnectionFactory).GetByOrderId(created.Id).Single().QuantityOrdered, Is.EqualTo(3));
        var date = DateTime.Today.AddDays(14).ToString("yyyy-MM-dd");
        output = await RunConsole("manager1", "3", created.Id.ToString(), "Ordered", "Verified console order", date, "0", "");
        Assert.That(output, Does.Contain("Order updated"));
        var edited = orders.GetById(created.Id)!;
        Assert.That(edited.Status, Is.EqualTo("Ordered"));
        Assert.That(edited.Notes, Is.EqualTo("Verified console order"));
        Assert.That(edited.ExpectedDeliveryDate!.Value.Date, Is.EqualTo(DateTime.Today.AddDays(14)));
    }

    [Test]
    public async Task Executable_EndOfInputAtLoginAndDuringCommand_ExitsCleanly()
    {
        await RunConsole();
        await RunConsole("manager1", "2");
    }

    [Test]
    public async Task Executable_InvalidQuantityAndForeignProduct_DoNotCorruptOrder()
    {
        var output = await RunConsole("manager1", "2", "1", "2", "1", "0", "1", "2", "0", "0", "");
        Assert.That(output, Does.Contain("Choose a product that belongs"));
        Assert.That(output, Does.Contain("Quantity must be positive"));
        Assert.That(output, Does.Contain("Order item added"));
    }
}
