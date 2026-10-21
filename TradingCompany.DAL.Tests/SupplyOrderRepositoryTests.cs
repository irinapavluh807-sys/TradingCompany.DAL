using TradingCompany.DAL.Models;
using TradingCompany.DAL.Repositories;

namespace TradingCompany.DAL.Tests;

public sealed class SupplyOrderRepositoryTests : RepositoryTestBase
{
    [Theory]
    [InlineData("Ordered")]
    [InlineData("Custom status")]
    [InlineData("O'Reilly")]
    public void CreateReadUpdateDelete_Works(string status)
    {
        var managers = new WarehouseManagerRepository(ConnectionFactory);
        var suppliers = new SupplierRepository(ConnectionFactory);
        var repository = new SupplyOrderRepository(ConnectionFactory);
        var suffix = NewSuffix();
        var managerId = CreateTestManager(suffix);
        var supplierId = CreateTestSupplier(suffix);

        Assert.True(repository.GetAll().Count >= 20);

        var id = repository.Create(new SupplyOrder
        {
            SupplierId = supplierId,
            ManagerId = managerId,
            Status = "Draft",
            OrderDate = DateTime.UtcNow,
            ExpectedDeliveryDate = DateTime.UtcNow.AddDays(7),
            Notes = "Repository order"
        });

        var created = repository.GetById(id);
        Assert.NotNull(created);
        Assert.Equal("Draft", created.Status);

        created.Status = status;
        created.Notes = "Updated repository order";
        Assert.True(repository.Update(created));

        var updated = repository.GetById(id)!;
        Assert.Equal(status, updated.Status);
        var matchingOrders = repository.GetByStatus(status);
        Assert.Contains(matchingOrders, order => order.Id == id);
        Assert.All(matchingOrders, order => Assert.Equal(status, order.Status));
        Assert.Empty(repository.GetByStatus("Missing status"));

        Assert.True(repository.Delete(id));
        Assert.Null(repository.GetById(id));
        Assert.True(suppliers.Delete(supplierId));
        Assert.True(managers.Delete(managerId));
    }
}
