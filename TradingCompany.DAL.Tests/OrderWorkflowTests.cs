using TradingCompany.BL;
using TradingCompany.DAL.Interfaces;
using TradingCompany.DAL.Repositories;
using TradingCompany.DTO.Dtos;
using TradingCompany.DTO.Models;
namespace TradingCompany.DAL.Tests;
[TestFixture]
public sealed class OrderWorkflowTests : RepositoryTestBase
{
    [Test] public async Task AsyncDetails_ReturnsDetailsOrNullForMissingAndForeignOrder()
    {
        Assert.That(await Workflow().DetailsAsync(1), Is.Not.Null);
        Assert.That(await Workflow().DetailsAsync(99999), Is.Null);
        Assert.That(await Workflow(2).DetailsAsync(1), Is.Null);
    }
    [Test] public void AsyncRead_CancelledToken_IsNotSwallowed()
    {
        using var cts = new CancellationTokenSource(); cts.Cancel();
        Assert.That(async () => await new SupplyOrderRepository(ConnectionFactory).GetByIdAsync(1, cts.Token), Throws.InstanceOf<OperationCanceledException>());
    }
    [Test] public async Task LegacyLowercaseStatus_IsNormalizedForBothInterfaces()
    {
        using var connection = ConnectionFactory.CreateConnection(); connection.Open();
        using var command = connection.CreateCommand(); command.CommandText = "UPDATE dbo.supply_orders SET status='ordered' WHERE id=1"; command.ExecuteNonQuery();
        var repository = new SupplyOrderRepository(ConnectionFactory);
        Assert.That(repository.GetById(1)!.Status, Is.EqualTo("Ordered"));
        Assert.That((await repository.GetByIdAsync(1))!.Status, Is.EqualTo("Ordered"));
    }
    private IOrderWorkflowService Workflow(int managerId=1)
    {
        var session=new UserSession();session.SignIn(new(managerId,"Manager","WarehouseManager"));
        return new OrderWorkflowService(new ManagerAccess(session),new WarehouseManagerRepository(ConnectionFactory),new SupplierRepository(ConnectionFactory),
            new ProductRepository(ConnectionFactory),new SupplyOrderRepository(ConnectionFactory),new SupplyOrderItemRepository(ConnectionFactory),new OrderWorkflowRepository(ConnectionFactory));
    }
    [Test] public void CreateWithCart_PersistsAllItemsAndTotals()
    {
        var workflow=Workflow();var id=workflow.Save(0,1,DateTime.Today.AddDays(7),"  Cart  ",[new(1,4)]);
        var details=workflow.Details(id);
        Assert.That(details.Order.Status,Is.EqualTo("Draft"));Assert.That(details.Order.Notes,Is.EqualTo("Cart"));
        Assert.That(details.Lines.Single().Quantity,Is.EqualTo(4));Assert.That(details.Total,Is.EqualTo(250m));
        Assert.That(details.Supplier.Name,Is.Not.Empty);Assert.That(details.ManagerName,Is.Not.Empty);
    }
    [Test] public void Save_EmptyOrMixedSupplierCart_DoesNotCreateHeader()
    {
        var workflow=Workflow();var orders=new SupplyOrderRepository(ConnectionFactory);var count=orders.GetAll().Count;
        Assert.Throws<BusinessRuleException>(()=>workflow.Save(0,1,DateTime.Today.AddDays(7),"",[]));
        Assert.Throws<BusinessRuleException>(()=>workflow.Save(0,1,DateTime.Today.AddDays(7),"",[new(1,1),new(2,1)]));
        Assert.That(orders.GetAll().Count,Is.EqualTo(count));
    }
    [Test] public void Repository_FailureOnSecondLine_RollsBackEntireNewOrder()
    {
        var orders=new SupplyOrderRepository(ConnectionFactory);var count=orders.GetAll().Count;
        var persistence=new OrderWorkflowRepository(ConnectionFactory);
        Assert.Throws<InvalidOperationException>(()=>persistence.Save(new SupplyOrder {ManagerId=1,SupplierId=1,ExpectedDeliveryDate=DateTime.Today.AddDays(7)},
            [new SupplyOrderItem {ProductId=1,QuantityOrdered=2,UnitPrice=62.50m},new SupplyOrderItem {ProductId=2,QuantityOrdered=2,UnitPrice=48.90m}]));
        Assert.That(orders.GetAll().Count,Is.EqualTo(count));
    }
    [Test] public void Repository_FailedEdit_RestoresOriginalLinesAndHeader()
    {
        var workflow=Workflow();var id=workflow.Save(0,1,DateTime.Today.AddDays(7),"original",[new(1,2)]);
        var order=workflow.Details(id).Order;order.Notes="must rollback";
        Assert.Throws<InvalidOperationException>(()=>new OrderWorkflowRepository(ConnectionFactory).Save(order,
            [new SupplyOrderItem {ProductId=1,QuantityOrdered=9,UnitPrice=62.50m},new SupplyOrderItem {ProductId=2,QuantityOrdered=1,UnitPrice=1}]));
        var details=workflow.Details(id);Assert.That(details.Order.Notes,Is.EqualTo("original"));Assert.That(details.Lines.Single().Quantity,Is.EqualTo(2));
    }
    [Test] public void Status_ChangesSeparatelyAndPreservesContent()
    {
        var workflow=Workflow();var id=workflow.Save(0,1,DateTime.Today.AddDays(7),"note",[new(1,2)]);
        workflow.ChangeStatus(id,"Ordered");
        var details=workflow.Details(id);Assert.That(details.Order.Status,Is.EqualTo("Ordered"));Assert.That(details.Order.Notes,Is.EqualTo("note"));
        Assert.That(details.Lines.Single().Quantity,Is.EqualTo(2));
        Assert.Throws<BusinessRuleException>(()=>workflow.ChangeStatus(id,"Draft"));
        workflow.ChangeStatus(id,"Delivered");
        Assert.Throws<BusinessRuleException>(()=>workflow.ChangeStatus(id,"Ordered"));
        Assert.Throws<BusinessRuleException>(()=>workflow.Save(id,1,DateTime.Today.AddDays(8),"edit",[new(1,2)]));
    }
    [Test] public void ForeignManager_CannotReadSaveOrChangeStatus()
    {
        var id=Workflow().Save(0,1,DateTime.Today.AddDays(7),"",[new(1,2)]);var other=Workflow(2);
        Assert.Throws<BusinessRuleException>(()=>other.Details(id));
        Assert.Throws<BusinessRuleException>(()=>other.Save(id,1,DateTime.Today.AddDays(8),"",[new(1,2)]));
        Assert.Throws<BusinessRuleException>(()=>other.ChangeStatus(id,"Ordered"));
    }
}
