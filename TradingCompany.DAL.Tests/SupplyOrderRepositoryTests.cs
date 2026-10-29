using TradingCompany.DTO.Models;
using TradingCompany.DAL.Repositories;

namespace TradingCompany.DAL.Tests;

[TestFixture]
public sealed class SupplyOrderRepositoryTests : RepositoryTestBase
{
    [Test]
    public void CreateReadUpdateDelete_Works()
    {
        var managers = new WarehouseManagerRepository(ConnectionFactory);
        var suppliers = new SupplierRepository(ConnectionFactory);
        var repository = new SupplyOrderRepository(ConnectionFactory);
        var suffix = NewSuffix();
        var managerId = CreateTestManager(suffix);
        var supplierId = CreateTestSupplier(suffix);

        Assert.That(repository.GetAll().Count >= 20, Is.True);

        var id = repository.Create(new SupplyOrder
        {
            SupplierId = supplierId,
            ManagerId = managerId,
            Status = "Draft",
            OrderDate = DateTime.UtcNow,
            ExpectedDeliveryDate = DateTime.UtcNow.AddDays(7),
            Notes = "Repository order"
        });

        var created = repository.GetById(id)!;
        Assert.That(created, Is.Not.Null);
        Assert.That(created.Status, Is.EqualTo("Draft"));

        created.Status = "Ordered";
        created.Notes = "Updated repository order";
        Assert.That(repository.Update(created), Is.True);

        var updated = repository.GetById(id)!;
        Assert.That(updated.Status, Is.EqualTo("Ordered"));
        Assert.That(repository.GetActiveOrders().Any(order => order.Id == id), Is.True);

        Assert.That(repository.Delete(id), Is.True);
        Assert.That(repository.GetById(id), Is.Null);
        Assert.That(suppliers.Delete(supplierId), Is.True);
        Assert.That(managers.Delete(managerId), Is.True);
    }

    [Test]
    public void MissingRecord_ReadUpdateDelete_ReturnExpectedResults()
    {
        var repository = new SupplyOrderRepository(ConnectionFactory);
        const int missingId = int.MaxValue;

        Assert.That(repository.GetById(missingId), Is.Null);
        Assert.That(repository.Update(new SupplyOrder { Id = missingId }), Is.False);
        Assert.That(repository.Delete(missingId), Is.False);
    }
}
