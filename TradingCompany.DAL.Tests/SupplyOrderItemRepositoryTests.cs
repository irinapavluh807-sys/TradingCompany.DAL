using TradingCompany.DTO.Models;
using TradingCompany.DAL.Repositories;

namespace TradingCompany.DAL.Tests;

[TestFixture]
public sealed class SupplyOrderItemRepositoryTests : RepositoryTestBase
{
    [Test]
    public void CreateReadUpdateDelete_Works()
    {
        var managers = new WarehouseManagerRepository(ConnectionFactory);
        var suppliers = new SupplierRepository(ConnectionFactory);
        var products = new ProductRepository(ConnectionFactory);
        var orders = new SupplyOrderRepository(ConnectionFactory);
        var repository = new SupplyOrderItemRepository(ConnectionFactory);
        var suffix = NewSuffix();
        var managerId = CreateTestManager(suffix);
        var supplierId = CreateTestSupplier(suffix);
        var productId = CreateTestProduct(supplierId, suffix);
        var orderId = CreateTestOrder(supplierId, managerId);

        Assert.That(repository.GetAll().Count >= 20, Is.True);

        var id = repository.Create(new SupplyOrderItem
        {
            OrderId = orderId,
            ProductId = productId,
            QuantityOrdered = 8,
            UnitPrice = 25.50m
        });

        var created = repository.GetById(id)!;
        Assert.That(created, Is.Not.Null);
        Assert.That(created.OrderId, Is.EqualTo(orderId));
        Assert.That(repository.GetByOrderId(orderId).Any(item => item.Id == id), Is.True);

        created.QuantityOrdered = 12;
        created.UnitPrice = 27.75m;
        Assert.That(repository.Update(created), Is.True);

        var updated = repository.GetById(id)!;
        Assert.That(updated.QuantityOrdered, Is.EqualTo(12));
        Assert.That(updated.UnitPrice, Is.EqualTo(27.75m));

        Assert.That(repository.Delete(id), Is.True);
        Assert.That(repository.GetById(id), Is.Null);
        Assert.That(orders.Delete(orderId), Is.True);
        Assert.That(products.Delete(productId), Is.True);
        Assert.That(suppliers.Delete(supplierId), Is.True);
        Assert.That(managers.Delete(managerId), Is.True);
    }

    [Test]
    public void MissingRecord_ReadUpdateDelete_ReturnExpectedResults()
    {
        var repository = new SupplyOrderItemRepository(ConnectionFactory);
        const int missingId = int.MaxValue;

        Assert.That(repository.GetById(missingId), Is.Null);
        Assert.That(repository.Update(new SupplyOrderItem { Id = missingId }), Is.False);
        Assert.That(repository.Delete(missingId), Is.False);
    }
}
