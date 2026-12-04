using Moq;
using TradingCompany.BL;
using TradingCompany.DAL.Interfaces;
using TradingCompany.DTO.Models;
using TradingCompany.DTO.Dtos;
using TradingCompany.ViewModels;
namespace TradingCompany.Application.Tests;
[TestFixture]
public class BusinessTests
{
    private Mock<IWarehouseManagerRepository> managers = null!;
    private Mock<ISupplierRepository> suppliers = null!;
    private Mock<IProductRepository> products = null!;
    private Mock<ISupplyOrderRepository> orders = null!;
    private Mock<ISupplyOrderItemRepository> items = null!;
    private SupplyOrderService service = null!;
    [SetUp] public void Setup()
    {
        managers = new(); suppliers = new(); products = new(); orders = new(); items = new();
        managers.Setup(m => m.GetById(1)).Returns(new WarehouseManager { Id = 1 });
        suppliers.Setup(s => s.GetById(2)).Returns(new Supplier { Id = 2, IsActive = true });
        products.Setup(p => p.GetById(3)).Returns(new Product { Id = 3, SupplierId = 2, UnitPrice = 12.50m });
        orders.Setup(o => o.GetById(4)).Returns(new SupplyOrder { Id = 4, ManagerId = 1, SupplierId = 2, OrderDate = DateTime.Today });
        items.Setup(i => i.GetByOrderId(4)).Returns(Array.Empty<SupplyOrderItem>());
        service = new(managers.Object, suppliers.Object, products.Object, orders.Object, items.Object);
    }
    [Test] public void Create_Valid_NormalizesAndPersists()
    {
        orders.Setup(o => o.Create(It.IsAny<SupplyOrder>())).Returns(42);
        Assert.That(service.Create(1, 2, DateTime.Today.AddDays(1), "  note  "), Is.EqualTo(42));
        orders.Verify(o => o.Create(It.Is<SupplyOrder>(x => x.ManagerId == 1 && x.SupplierId == 2 && x.Status == "Draft" && x.Notes == "note")), Times.Once);
    }
    [Test] public void Create_UnknownManager_Denied() => Assert.Throws<BusinessRuleException>(() => service.Create(9, 2, DateTime.Today, ""));
    [Test] public void Create_InactiveSupplier_Denied()
    {
        suppliers.Setup(s => s.GetById(2)).Returns(new Supplier { Id = 2, IsActive = false });
        Assert.Throws<BusinessRuleException>(() => service.Create(1, 2, DateTime.Today, ""));
        orders.Verify(o => o.Create(It.IsAny<SupplyOrder>()), Times.Never);
    }
    [Test] public void Create_PastDate_Denied() => Assert.Throws<BusinessRuleException>(() => service.Create(1, 2, DateTime.Today.AddDays(-1), ""));
    [Test] public void Create_LongNotes_Denied() => Assert.Throws<BusinessRuleException>(() => service.Create(1, 2, DateTime.Today, new string('a', 501)));
    [Test] public void AddItem_UsesCatalogPrice()
    {
        service.AddItem(1, 4, 3, 5);
        items.Verify(i => i.Create(It.Is<SupplyOrderItem>(x => x.OrderId == 4 && x.ProductId == 3 && x.QuantityOrdered == 5 && x.UnitPrice == 12.50m)), Times.Once);
    }
    [TestCase(0)] [TestCase(-1)] public void AddItem_InvalidQuantity_Denied(int qty) => Assert.Throws<BusinessRuleException>(() => service.AddItem(1, 4, 3, qty));
    [Test] public void AddItem_WrongSupplier_Denied()
    {
        products.Setup(p => p.GetById(3)).Returns(new Product { Id = 3, SupplierId = 9 });
        Assert.Throws<BusinessRuleException>(() => service.AddItem(1, 4, 3, 1));
    }
    [Test] public void AddItem_Duplicate_Denied()
    {
        items.Setup(i => i.GetByOrderId(4)).Returns(new[] { new SupplyOrderItem { ProductId = 3 } });
        Assert.Throws<BusinessRuleException>(() => service.AddItem(1, 4, 3, 1));
    }
    [Test] public void AddItem_OtherManager_Denied()
    {
        orders.Setup(o => o.GetById(4)).Returns(new SupplyOrder { Id = 4, ManagerId = 2 });
        Assert.Throws<BusinessRuleException>(() => service.AddItem(1, 4, 3, 1));
    }
    [TestCase("Ordered")] [TestCase("Shipped")] [TestCase("Delivered")] [TestCase("Cancelled")]
    public void AddItem_NonDraft_Denied(string status)
    {
        orders.Setup(o => o.GetById(4)).Returns(new SupplyOrder { Id = 4, ManagerId = 1, Status = status });
        Assert.Throws<BusinessRuleException>(() => service.AddItem(1, 4, 3, 1));
    }
    [TestCase("Delivered")] [TestCase("Cancelled")] public void Update_Closed_Denied(string status)
    {
        orders.Setup(o => o.GetById(4)).Returns(new SupplyOrder { Id = 4, ManagerId = 1, Status = status });
        Assert.Throws<BusinessRuleException>(() => service.Update(1, new SupplyOrder { Id = 4 }));
    }
    [Test] public void Update_ImmutableOwnershipAndSupplier()
    {
        orders.Setup(o => o.Update(It.IsAny<SupplyOrder>())).Returns(true);
        service.Update(1, new SupplyOrder { Id = 4, ManagerId = 99, SupplierId = 99, Status = "Ordered", ExpectedDeliveryDate = DateTime.Today.AddDays(1) });
        orders.Verify(o => o.Update(It.Is<SupplyOrder>(x => x.ManagerId == 1 && x.SupplierId == 2 && x.Status == "Ordered")), Times.Once);
    }
    [Test] public void Update_InvalidStatus_Denied() => Assert.Throws<BusinessRuleException>(() => service.Update(1, new SupplyOrder { Id = 4, Status = "Bad" }));
    [Test] public void Session_AnonymousAndWrongRoleDenied()
    {
        var session = new UserSession(); var access = new ManagerAccess(session);
        Assert.Throws<BusinessRuleException>(() => access.RequireManager());
        session.SignIn(new(1, "Reader", "Reader"));
        Assert.Throws<BusinessRuleException>(() => access.RequireManager());
        session.SignIn(new(1, "Manager", "WarehouseManager"));
        Assert.That(access.RequireManager(), Is.EqualTo(1));
        session.SignOut(); Assert.Throws<BusinessRuleException>(() => access.RequireManager());
    }
    [Test] public void Password_SaltedAndVerified()
    {
        var hash = PasswordHasher.Hash("Manager123!");
        Assert.That(PasswordHasher.Hash("Manager123!"), Is.Not.EqualTo(hash));
        Assert.That(PasswordHasher.Verify("Manager123!", hash), Is.True);
        Assert.That(PasswordHasher.Verify("wrong", hash), Is.False);
        Assert.That(PasswordHasher.Verify("demo", "demo-password-hash"), Is.False);
    }
    [Test] public void Auth_LoginAndLogout()
    {
        var session = new UserSession(); var auth = new AuthService(managers.Object, session);
        managers.Setup(m => m.GetByUsername("manager1")).Returns(new WarehouseManager { Id = 1, FullName = "Olena", PasswordHash = PasswordHasher.Hash("secret") });
        auth.Login(" manager1 ", "secret"); Assert.That(session.Current?.ManagerId, Is.EqualTo(1));
        auth.Logout(); Assert.That(session.Current, Is.Null);
        Assert.Throws<BusinessRuleException>(() => auth.Login("manager1", "wrong"));
        Assert.That(session.Current, Is.Null);
    }
}
[TestFixture]
public class ViewModelTests
{
    [Test] public void OrderEditor_ValidatesAllFields()
    {
        var vm = new OrderEditorViewModel(); Assert.That(vm.HasErrors, Is.True);
        vm.Supplier = new Supplier { Id = 1 }; vm.ExpectedDate = DateTime.Today; Assert.That(vm.HasErrors, Is.False);
        vm.Notes = new string('a', 501); Assert.That(vm.HasErrors, Is.True);
        vm.Notes = ""; vm.ExpectedDate = DateTime.Today.AddDays(-1); Assert.That(vm.HasErrors, Is.True);
        vm.ExpectedDate = DateTime.Today; vm.Status = "bad"; Assert.That(vm.HasErrors, Is.True);
    }
    [TestCase("")] [TestCase("0")] [TestCase("-1")] [TestCase("1.5")] [TestCase("x")] [TestCase("2147483648")]
    public void ItemEditor_InvalidQuantity(string quantity)
    {
        var vm = new ItemEditorViewModel { Product = new Product(), Quantity = quantity };
        Assert.That(vm.HasErrors, Is.True);
    }
    [Test] public void Editor_DoesNotMutateSelectedOrder()
    {
        var order = new SupplyOrder { Id = 1, Notes = "original" };
        var vm = new OrderEditorViewModel(order, new Supplier { Id = 1 }) { Notes = "changed" };
        Assert.That(order.Notes, Is.EqualTo("original"));
    }
    [Test] public async Task AsyncCommand_PreventsDoubleExecutionAndResetsAfterFailure()
    {
        var completion = new TaskCompletionSource(); var count = 0;
        var command = new AsyncRelayCommand(async () => { count++; await completion.Task; });
        var running = command.ExecuteAsync(); Assert.That(command.CanExecute(null), Is.False);
        await command.ExecuteAsync(); Assert.That(count, Is.EqualTo(1));
        completion.SetResult(); await running; Assert.That(command.CanExecute(null), Is.True);
        var failing = new AsyncRelayCommand(() => throw new InvalidOperationException());
        Assert.ThrowsAsync<InvalidOperationException>(() => failing.ExecuteAsync()); Assert.That(failing.IsRunning, Is.False);
    }
    [Test] public async Task Login_RejectsEmptyFieldsAndReportsFailure()
    {
        var auth = new Mock<IAuthService>(); var vm = new LoginViewModel(auth.Object);
        Assert.That(vm.LoginCommand.CanExecute(null), Is.False);
        vm.Username = "manager1"; vm.Password = "bad";
        auth.Setup(a => a.TryLogin("manager1", "bad")).Returns(new LoginAttempt(false, "Неправильний пароль"));
        await vm.LoginCommand.ExecuteAsync(); Assert.That(vm.Message, Is.EqualTo("Неправильний пароль")); Assert.That(vm.IsBusy, Is.False);
    }
    [Test] public async Task Main_LoadsDataAndGuardsCommands()
    {
        var service = new Mock<IWarehouseService>();
        service.Setup(s => s.Inventory("", InventorySortField.Name, false)).Returns(new[] { new InventoryItem { ProductName = "Coffee" } });
        service.Setup(s => s.Orders(true)).Returns(Array.Empty<SupplyOrder>());
        service.Setup(s => s.Suppliers()).Returns(Array.Empty<Supplier>());
        var session = new UserSession(); session.SignIn(new(1, "Olena", "WarehouseManager"));
        var vm = new MainViewModel(service.Object, session, Mock.Of<IAuthService>(), Mock.Of<IDialogService>());
        Assert.That(vm.SaveCommand.CanExecute(null), Is.False); Assert.That(vm.AddItemCommand.CanExecute(null), Is.False);
        await vm.LoadCommand.ExecuteAsync(); Assert.That(vm.Inventory.Single().ProductName, Is.EqualTo("Coffee")); Assert.That(vm.CanEdit, Is.True);
        vm.Search = new string('a', 151); Assert.That(vm.SearchCommand.CanExecute(null), Is.False);
    }
}
