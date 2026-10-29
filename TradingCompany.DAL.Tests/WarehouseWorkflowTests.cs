using TradingCompany.BL;
using TradingCompany.DAL.Repositories;
using TradingCompany.DTO.Models;
using TradingCompany.ViewModels;
namespace TradingCompany.DAL.Tests;
[TestFixture]
public sealed class WarehouseWorkflowTests : RepositoryTestBase
{
    [Test]
    public async Task ManagerWorkflow_LoginCreateAddEditCompleteLogout()
    {
        var managers = new WarehouseManagerRepository(ConnectionFactory);
        var suppliers = new SupplierRepository(ConnectionFactory);
        var products = new ProductRepository(ConnectionFactory);
        var orders = new SupplyOrderRepository(ConnectionFactory);
        var items = new SupplyOrderItemRepository(ConnectionFactory);
        var manager = managers.GetByUsername("manager1")!;
        manager.PasswordHash = PasswordHasher.Hash("Integration123!"); managers.Update(manager);
        var session = new UserSession(); var auth = new AuthService(managers, session);
        var warehouse = new WarehouseService(new ManagerAccess(session), new SupplyOrderService(managers, suppliers, products, orders, items), products, suppliers, orders, items);
        Assert.Throws<BusinessRuleException>(() => warehouse.Orders(true));
        auth.Login("manager1", "Integration123!");
        var vm = new MainViewModel(warehouse, session, auth, new ConfirmDialog());
        await vm.LoadCommand.ExecuteAsync();
        Assert.That(vm.Inventory, Is.Not.Empty);
        vm.NewOrderCommand.Execute(null);
        var supplier = vm.Suppliers.First(s => s.IsActive && products.GetAll().Any(p => p.SupplierId == s.Id));
        vm.Editor.Supplier = supplier; vm.Editor.ExpectedDate = DateTime.Today.AddDays(7); vm.Editor.Notes = "Integration workflow";
        await vm.SaveCommand.ExecuteAsync();
        var id = vm.Editor.Id; Assert.That(id, Is.GreaterThan(0), vm.Message);
        Assert.That(vm.Products, Is.Not.Empty);
        vm.ItemEditor.Product = vm.Products.First(); vm.ItemEditor.Quantity = "3";
        await vm.AddItemCommand.ExecuteAsync();
        Assert.That(vm.Items.Single().QuantityOrdered, Is.EqualTo(3), vm.Message);
        vm.SelectedItem = vm.Items.Single(); await vm.RemoveItemCommand.ExecuteAsync();
        Assert.That(vm.Items, Is.Empty, vm.Message);
        await vm.AddItemCommand.ExecuteAsync();
        vm.Editor.Status = "Ordered"; await vm.SaveCommand.ExecuteAsync();
        Assert.That(orders.GetById(id)!.Status, Is.EqualTo("Ordered"), vm.Message);
        vm.Editor.Status = "Delivered";
        Assert.That(vm.SaveCommand.CanExecute(null), Is.True);
        await vm.SaveCommand.ExecuteAsync();
        Assert.That(orders.GetById(id)!.Status, Is.EqualTo("Delivered"), vm.Message);
        Assert.That(vm.SaveCommand.CanExecute(null), Is.False);
        vm.NewOrderCommand.Execute(null); vm.Editor.Supplier = supplier;
        await vm.SaveCommand.ExecuteAsync();
        var draftId = vm.Editor.Id;
        vm.SelectedOrder = vm.Orders.Single(o => o.Id == draftId);
        await vm.DeleteOrderCommand.ExecuteAsync();
        Assert.That(orders.GetById(draftId), Is.Null);
        vm.LogoutCommand.Execute(null);
        Assert.Throws<BusinessRuleException>(() => warehouse.Inventory("", DTO.Dtos.InventorySortField.Name, false));
    }
    private sealed class ConfirmDialog : IDialogService { public bool Confirm(string message) => true; }
}
