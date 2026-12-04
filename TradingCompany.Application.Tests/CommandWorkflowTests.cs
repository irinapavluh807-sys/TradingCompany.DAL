using Moq;
using TradingCompany.BL;
using TradingCompany.DAL.Interfaces;
using TradingCompany.DTO.Dtos;
using TradingCompany.DTO.Models;
using TradingCompany.ViewModels;
namespace TradingCompany.Application.Tests;
[TestFixture]
public class CommandWorkflowTests
{
    private Mock<IWarehouseService> service = null!;
    private MainViewModel vm = null!;
    private Supplier supplier = null!;
    [SetUp] public void Setup()
    {
        supplier = new Supplier { Id = 1, Name = "Supplier" };
        service = new();
        service.Setup(s => s.Inventory(It.IsAny<string>(), It.IsAny<InventorySortField>(), It.IsAny<bool>())).Returns(Array.Empty<InventoryItem>());
        service.Setup(s => s.Orders(It.IsAny<bool>())).Returns(Array.Empty<SupplyOrder>());
        service.Setup(s => s.Suppliers()).Returns(new[] { supplier });
        service.Setup(s => s.Products(1)).Returns(new[] { new Product { Id = 2, SupplierId = 1 } });
        vm = new(service.Object, new UserSession(), Mock.Of<IAuthService>(), Mock.Of<IDialogService>());
    }
    [Test] public async Task Save_BusinessFailureRemainsVisibleAndDoesNotReload()
    {
        vm.Editor.Supplier = supplier;
        service.Setup(s => s.CreateOrder(1, It.IsAny<DateTime>(), "")).Throws(new BusinessRuleException("Постачальник неактивний"));
        await vm.SaveCommand.ExecuteAsync();
        Assert.That(vm.Message, Is.EqualTo("Постачальник неактивний"));
        service.Verify(s => s.Orders(It.IsAny<bool>()), Times.Never);
        Assert.That(vm.IsBusy, Is.False); Assert.That(vm.Editor.Id, Is.Zero);
    }
    [Test] public async Task Save_ValidDraftLoadsProductsAndPreservesSupplier()
    {
        vm.Editor.Supplier = supplier;
        service.Setup(s => s.CreateOrder(1, It.IsAny<DateTime>(), "")).Returns(9);
        await vm.SaveCommand.ExecuteAsync();
        Assert.That(vm.Editor.Id, Is.EqualTo(9)); Assert.That(vm.Editor.Supplier?.Id, Is.EqualTo(1));
        Assert.That(vm.Products.Single().Id, Is.EqualTo(2)); Assert.That(vm.Message, Does.Contain("збережено"));
    }
    [Test] public async Task Busy_DisablesAllMutatingCommandsAndRestoresAfterLoadFailure()
    {
        using var entered = new ManualResetEventSlim(); using var release = new ManualResetEventSlim();
        service.Setup(s => s.Inventory(It.IsAny<string>(), It.IsAny<InventorySortField>(), It.IsAny<bool>())).Returns(() => {
            entered.Set(); release.Wait(TimeSpan.FromSeconds(5)); throw new InvalidOperationException();
        });
        var loading = vm.LoadCommand.ExecuteAsync();
        try
        {
            Assert.That(entered.Wait(TimeSpan.FromSeconds(5)), Is.True);
            Assert.That(vm.IsBusy, Is.True); Assert.That(vm.CanEdit, Is.False);
            Assert.That(vm.NewOrderCommand.CanExecute(null), Is.False); Assert.That(vm.LogoutCommand.CanExecute(null), Is.False);
        }
        finally { release.Set(); await loading; }
        Assert.That(vm.IsBusy, Is.False); Assert.That(vm.Message, Does.Contain("Помилка доступу"));
    }
    [TestCase("x")] [TestCase("31.02.2027")] [TestCase("")]
    public void DateText_InvalidValueDisablesSaving(string value)
    {
        vm.Editor.Supplier = supplier; vm.Editor.ExpectedDateText = value;
        Assert.That(vm.Editor.HasErrors, Is.True); Assert.That(vm.SaveCommand.CanExecute(null), Is.False);
    }
    [Test] public void Editor_ClosingStatusCanBeSavedButPersistedClosedOrderCannot()
    {
        var editor = new OrderEditorViewModel(new SupplyOrder { Id = 1, Status = "Ordered" }, supplier);
        editor.Status = "Delivered"; Assert.That(editor.CanEdit, Is.True);
        var closed = new OrderEditorViewModel(new SupplyOrder { Id = 1, Status = "Delivered" }, supplier);
        Assert.That(closed.CanEdit, Is.False);
    }
    [Test] public void WarehouseService_WrongRoleCannotReadOrWrite()
    {
        var session = new UserSession(); session.SignIn(new(1, "Viewer", "Viewer"));
        var orders = new Mock<ISupplyOrderRepository>(MockBehavior.Strict);
        var service = new WarehouseService(new ManagerAccess(session), Mock.Of<ISupplyOrderService>(), Mock.Of<IProductRepository>(), Mock.Of<ISupplierRepository>(), orders.Object, Mock.Of<ISupplyOrderItemRepository>());
        Assert.Throws<BusinessRuleException>(() => service.Orders(false));
        Assert.Throws<BusinessRuleException>(() => service.CreateOrder(1, DateTime.Today, ""));
        Assert.Throws<BusinessRuleException>(() => service.DeleteOrder(1));
        orders.VerifyNoOtherCalls();
    }

    [Test] public async Task DuplicateItem_ShowsActionableMessageWithoutCallingServiceAndKeepsInput()
    {
        vm.Editor.Supplier = supplier;
        service.Setup(s => s.CreateOrder(1, It.IsAny<DateTime>(), "")).Returns(9);
        await vm.SaveCommand.ExecuteAsync();
        var product = vm.Products.Single();
        vm.ItemEditor.Product = product;
        vm.ItemEditor.Quantity = "7";
        vm.Items.Add(new SupplyOrderItem { Id = 3, OrderId = 9, ProductId = product.Id, QuantityOrdered = 2 });
        await vm.AddItemCommand.ExecuteAsync();
        Assert.That(vm.IsError, Is.True);
        Assert.That(vm.HasMessage, Is.True);
        Assert.That(vm.Message, Does.Contain("уже є").And.Contain("Оберіть інший"));
        Assert.That(vm.ItemEditor.Product, Is.SameAs(product));
        Assert.That(vm.ItemEditor.Quantity, Is.EqualTo("7"));
        Assert.That(vm.Items.Count, Is.EqualTo(1));
        Assert.That(vm.IsBusy, Is.False);
        service.Verify(s => s.AddItem(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never);
        vm.DismissMessageCommand.Execute(null);
        Assert.That(vm.HasMessage, Is.False);
        Assert.That(vm.ItemEditor.Quantity, Is.EqualTo("7"));
        vm.NewOrderCommand.Execute(null);
        Assert.That(vm.IsError, Is.False);
    }

    [Test] public async Task Login_ExpectedFailureDoesNotThrowAndAllowsRetry()
    {
        var managers = new Mock<IWarehouseManagerRepository>();
        managers.Setup(m => m.GetByUsername("manager1")).Returns(new WarehouseManager {
            Id = 1, Username = "manager1", PasswordHash = PasswordHasher.Hash("Correct123!") });
        var session = new UserSession();
        var auth = new AuthService(managers.Object, session);
        var vm = new LoginViewModel(auth) { Username = "manager1", Password = "wrong" };
        var firstChanceErrors = new List<Exception>();
        EventHandler<System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs> handler = (_, e) => {
            if (e.Exception is BusinessRuleException) firstChanceErrors.Add(e.Exception);
        };
        AppDomain.CurrentDomain.FirstChanceException += handler;
        try { await vm.LoginCommand.ExecuteAsync(); }
        finally { AppDomain.CurrentDomain.FirstChanceException -= handler; }
        Assert.That(firstChanceErrors, Is.Empty);
        Assert.That(vm.Message, Does.Contain("Неправильний логін або пароль"));
        Assert.That(vm.IsError, Is.True);
        Assert.That(vm.Password, Is.EqualTo("wrong"));
        Assert.That(vm.LoginCommand.CanExecute(null), Is.True);
        vm.Password = "Correct123!";
        await vm.LoginCommand.ExecuteAsync();
        Assert.That(session.Current?.ManagerId, Is.EqualTo(1));
        Assert.That(vm.HasMessage, Is.False);
        Assert.That(vm.Password, Is.Empty);
    }
}
