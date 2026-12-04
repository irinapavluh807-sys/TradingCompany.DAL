using Moq;
using TradingCompany.BL;
using TradingCompany.DTO.Dtos;
using TradingCompany.DTO.Models;
using TradingCompany.ViewModels;
namespace TradingCompany.Application.Tests;
[TestFixture]
public sealed class OrderWorkspaceTests
{
    private Mock<IOrderWorkflowService> service=null!;
    private OrderWorkspaceViewModel vm=null!;
    [SetUp] public async Task Setup()
    {
        service=new();service.Setup(s=>s.Suppliers()).Returns([new Supplier {Id=1,Name="Supplier"}]);
        service.Setup(s=>s.Products(1)).Returns([new Product {Id=2,SupplierId=1,Name="Product",Sku="ABC",UnitPrice=12.50m}]);
        vm=new(service.Object,Mock.Of<IDialogService>());await vm.InitializeCommand.ExecuteAsync();
        vm.Editor.Supplier=vm.Suppliers.Single();await vm.ProductsTask;
        vm.ItemEditor.Product=vm.Products.Single();vm.ItemEditor.Quantity="3";
    }
    [Test] public void Cart_AddsAndMergesWithoutPersisting()
    {
        vm.AddLineCommand.Execute(null);vm.AddLineCommand.Execute(null);
        Assert.That(vm.Lines.Single().ParsedQuantity,Is.EqualTo(6));Assert.That(vm.Total,Is.EqualTo(75m));
        Assert.That(vm.CanSelectSupplier,Is.False);
        service.Verify(s=>s.Save(It.IsAny<int>(),It.IsAny<int>(),It.IsAny<DateTime>(),It.IsAny<string>(),It.IsAny<IReadOnlyList<OrderLineRequest>>()),Times.Never);
    }
    [Test] public void InvalidQuantity_DisablesSaveAndCanBeCorrected()
    {
        vm.AddLineCommand.Execute(null);vm.Lines.Single().Quantity="bad";
        Assert.That(vm.SaveCommand.CanExecute(null),Is.False);vm.Lines.Single().Quantity="4";
        Assert.That(vm.SaveCommand.CanExecute(null),Is.True);Assert.That(vm.Total,Is.EqualTo(50m));
    }
    [Test] public async Task SaveFailure_PreservesWholeCartAndShowsError()
    {
        vm.AddLineCommand.Execute(null);
        service.Setup(s=>s.Save(It.IsAny<int>(),It.IsAny<int>(),It.IsAny<DateTime>(),It.IsAny<string>(),It.IsAny<IReadOnlyList<OrderLineRequest>>())).Throws(new BusinessRuleException("Перевірте товари"));
        await vm.SaveCommand.ExecuteAsync();Assert.That(vm.Message,Is.EqualTo("Перевірте товари"));
        Assert.That(vm.Lines.Single().ParsedQuantity,Is.EqualTo(3));Assert.That(vm.IsBusy,Is.False);Assert.That(vm.HasUnsavedChanges,Is.True);
    }
    [Test] public void RemoveLastLine_AllowsChangingSupplierAndDisablesSave()
    {
        vm.AddLineCommand.Execute(null);vm.SelectedLine=vm.Lines.Single();vm.RemoveLineCommand.Execute(null);
        Assert.That(vm.CanSelectSupplier,Is.True);Assert.That(vm.SaveCommand.CanExecute(null),Is.False);
    }
    [Test] public async Task Status_ClosesOnlyAfterSavingAndBusyIsReset()
    {
        var status=new OrderStatusViewModel(service.Object,Mock.Of<IDialogService>(),new SupplyOrder {Id=7,Status="Draft"});
        status.Selected=status.Options.Single(s=>s.Value=="Ordered");var closed=false;
        status.RequestClose+=()=>{Assert.That(status.IsBusy,Is.False);closed=true;};
        await status.SaveCommand.ExecuteAsync();Assert.That(closed,Is.True);
        service.Verify(s=>s.ChangeStatus(7,"Ordered"),Times.Once);
    }
}
