using TradingCompany.DTO.Models;
using TradingCompany.DAL.Repositories;

namespace TradingCompany.DAL.Tests;

[TestFixture]
public sealed class WarehouseStockRepositoryTests : RepositoryTestBase
{
    [Test]
    public void CreateReadUpdateDelete_Works()
    {
        var suppliers = new SupplierRepository(ConnectionFactory);
        var products = new ProductRepository(ConnectionFactory);
        var repository = new WarehouseStockRepository(ConnectionFactory);
        var suffix = NewSuffix();
        var supplierId = CreateTestSupplier(suffix);
        var productId = CreateTestProduct(supplierId, suffix);

        Assert.That(repository.GetAll().Count >= 20, Is.True);

        var id = repository.Create(new WarehouseStock
        {
            ProductId = productId,
            QuantityOnHand = 25,
            ReservedQuantity = 2,
            UpdatedAt = DateTime.UtcNow
        });

        var created = repository.GetById(id)!;
        Assert.That(created, Is.Not.Null);
        Assert.That(created.ProductId, Is.EqualTo(productId));
        Assert.That(repository.GetByProductId(productId), Is.Not.Null);

        created.QuantityOnHand = 35;
        created.ReservedQuantity = 4;
        Assert.That(repository.Update(created), Is.True);

        var updated = repository.GetById(id)!;
        Assert.That(updated.QuantityOnHand, Is.EqualTo(35));
        Assert.That(updated.ReservedQuantity, Is.EqualTo(4));

        Assert.That(repository.Delete(id), Is.True);
        Assert.That(repository.GetById(id), Is.Null);
        Assert.That(products.Delete(productId), Is.True);
        Assert.That(suppliers.Delete(supplierId), Is.True);
    }

    [Test]
    public void MissingRecord_ReadUpdateDelete_ReturnExpectedResults()
    {
        var repository = new WarehouseStockRepository(ConnectionFactory);
        const int missingId = int.MaxValue;

        Assert.That(repository.GetById(missingId), Is.Null);
        Assert.That(repository.Update(new WarehouseStock { Id = missingId }), Is.False);
        Assert.That(repository.Delete(missingId), Is.False);
    }
}
