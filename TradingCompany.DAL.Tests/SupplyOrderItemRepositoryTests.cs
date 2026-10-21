using TradingCompany.DAL.Models;
using TradingCompany.DAL.Repositories;

namespace TradingCompany.DAL.Tests;

public sealed class SupplyOrderItemRepositoryTests : RepositoryTestBase
{
    [Theory]
    [InlineData(8, 25.50)]
    [InlineData(0, -25.50)]
    [InlineData(-8, -25.50)]
    public void CreateReadUpdateDelete_Works(int quantityOrdered, double unitPrice)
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

        Assert.True(repository.GetAll().Count >= 20);

        var id = repository.Create(new SupplyOrderItem
        {
            OrderId = orderId,
            ProductId = productId,
            QuantityOrdered = quantityOrdered,
            UnitPrice = (decimal)unitPrice
        });

        var created = repository.GetById(id);
        Assert.NotNull(created);
        Assert.Equal(orderId, created.OrderId);
        Assert.Equal(quantityOrdered, created.QuantityOrdered);
        Assert.Equal((decimal)unitPrice, created.UnitPrice);
        Assert.Contains(repository.GetByOrderId(orderId), item => item.Id == id);

        created.QuantityOrdered = 12;
        created.UnitPrice = 27.75m;
        Assert.True(repository.Update(created));

        var updated = repository.GetById(id)!;
        Assert.Equal(12, updated.QuantityOrdered);
        Assert.Equal(27.75m, updated.UnitPrice);

        Assert.True(repository.Delete(id));
        Assert.Null(repository.GetById(id));
        Assert.True(orders.Delete(orderId));
        Assert.True(products.Delete(productId));
        Assert.True(suppliers.Delete(supplierId));
        Assert.True(managers.Delete(managerId));
    }
}
