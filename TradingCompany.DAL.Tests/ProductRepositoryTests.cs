using TradingCompany.DTO.Dtos;
using TradingCompany.DTO.Models;
using TradingCompany.DAL.Repositories;

namespace TradingCompany.DAL.Tests;

[TestFixture]
public sealed class ProductRepositoryTests : RepositoryTestBase
{
    [Test]
    public void CreateReadUpdateDelete_Works()
    {
        var suppliers = new SupplierRepository(ConnectionFactory);
        var repository = new ProductRepository(ConnectionFactory);
        var suffix = NewSuffix();
        var supplierId = CreateTestSupplier(suffix);

        Assert.That(repository.GetAll().Count >= 20, Is.True);

        var id = repository.Create(new Product
        {
            SupplierId = supplierId,
            Sku = $"PRODUCT-{suffix}",
            Name = "Repository Product",
            Description = "Repository test product",
            UnitPrice = 44.40m,
            UnitOfMeasure = "piece",
            MinimumStockLevel = 9
        });

        var created = repository.GetById(id)!;
        Assert.That(created, Is.Not.Null);
        Assert.That(created.Sku, Is.EqualTo($"PRODUCT-{suffix}"));

        created.UnitPrice = 55.50m;
        created.MinimumStockLevel = 11;
        Assert.That(repository.Update(created), Is.True);

        var updated = repository.GetById(id)!;
        Assert.That(updated.UnitPrice, Is.EqualTo(55.50m));
        Assert.That(updated.MinimumStockLevel, Is.EqualTo(11));

        var inventoryMatches = repository.SearchInventory("Repository Product", InventorySortField.Name);
        Assert.That(inventoryMatches.Any(item => item.ProductId == id), Is.True);

        Assert.That(repository.Delete(id), Is.True);
        Assert.That(repository.GetById(id), Is.Null);
        Assert.That(suppliers.Delete(supplierId), Is.True);
    }

    [Test]
    public void MissingRecord_ReadUpdateDelete_ReturnExpectedResults()
    {
        var repository = new ProductRepository(ConnectionFactory);
        const int missingId = int.MaxValue;

        Assert.That(repository.GetById(missingId), Is.Null);
        Assert.That(repository.Update(new Product { Id = missingId }), Is.False);
        Assert.That(repository.Delete(missingId), Is.False);
    }
}
