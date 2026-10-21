using TradingCompany.DAL.Models;
using TradingCompany.DAL.Repositories;

namespace TradingCompany.DAL.Tests;

public sealed class WarehouseStockRepositoryTests : RepositoryTestBase
{
    [Theory]
    [InlineData(25, 2)]
    [InlineData(-25, -2)]
    [InlineData(2, 25)]
    public void CreateReadUpdateDelete_Works(int quantityOnHand, int reservedQuantity)
    {
        var suppliers = new SupplierRepository(ConnectionFactory);
        var products = new ProductRepository(ConnectionFactory);
        var repository = new WarehouseStockRepository(ConnectionFactory);
        var suffix = NewSuffix();
        var supplierId = CreateTestSupplier(suffix);
        var productId = CreateTestProduct(supplierId, suffix);

        Assert.True(repository.GetAll().Count >= 20);

        var id = repository.Create(new WarehouseStock
        {
            ProductId = productId,
            QuantityOnHand = quantityOnHand,
            ReservedQuantity = reservedQuantity,
            UpdatedAt = DateTime.UtcNow
        });

        var created = repository.GetById(id);
        Assert.NotNull(created);
        Assert.Equal(productId, created.ProductId);
        Assert.Equal(quantityOnHand, created.QuantityOnHand);
        Assert.Equal(reservedQuantity, created.ReservedQuantity);
        Assert.NotNull(repository.GetByProductId(productId));

        created.QuantityOnHand = 35;
        created.ReservedQuantity = 4;
        Assert.True(repository.Update(created));

        var updated = repository.GetById(id)!;
        Assert.Equal(35, updated.QuantityOnHand);
        Assert.Equal(4, updated.ReservedQuantity);

        Assert.True(repository.Delete(id));
        Assert.Null(repository.GetById(id));
        Assert.True(products.Delete(productId));
        Assert.True(suppliers.Delete(supplierId));
    }
}
