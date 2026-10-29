using System.Diagnostics;
using System.Windows.Data;
using TradingCompany.DAL.Data;
using TradingCompany.DAL.Repositories;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Moq;
using TradingCompany.BL;
using TradingCompany.DTO.Dtos;
using TradingCompany.DTO.Models;
using TradingCompany.ViewModels;
using TradingCompany.WPF;
namespace TradingCompany.WPF.Tests;
[TestFixture, Apartment(ApartmentState.STA)]
public class WindowTests
{
    private static Application? application;
    [Test] public void Views_RenderWithoutBindingErrors_AndCommandsCreateOrder()
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        application ??= new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        application.Resources.MergedDictionaries.Clear();
        application.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/TradingCompany.WPF;component/Styles.xaml", UriKind.Relative) });
        using var log = new StringWriter();
        using var listener = new TextWriterTraceListener(log);
        PresentationTraceSources.DataBindingSource.Listeners.Add(listener);
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
        var supplier = new Supplier { Id = 1, Name = "Тестовий постачальник" };
        var product = new Product { Id = 2, SupplierId = 1, Name = "Кава", UnitPrice = 250 };
        var service = new Mock<IWarehouseService>();
        service.Setup(s => s.Inventory("", InventorySortField.Name, false)).Returns(new[] { new InventoryItem { Sku = "COF-001", ProductName = "Кава", SupplierName = supplier.Name, UnitPrice = 250, QuantityOnHand = 80 } });
        service.Setup(s => s.Orders(true)).Returns(Array.Empty<SupplyOrder>());
        service.Setup(s => s.Suppliers()).Returns(new[] { supplier });
        service.Setup(s => s.Products(1)).Returns(new[] { product });
        service.Setup(s => s.CreateOrder(1, It.IsAny<DateTime>(), "")).Returns(42);
        var session = new UserSession(); session.SignIn(new(1, "Завідувач складу", "WarehouseManager"));
        var vm = new MainViewModel(service.Object, session, Mock.Of<IAuthService>(), Mock.Of<IDialogService>());
        var main = new MainWindow { DataContext = vm };
        var loginVm = new LoginViewModel(Mock.Of<IAuthService>());
        var login = new LoginWindow { DataContext = loginVm };
        try
        {
            login.Show(); Pump();
            var loginPassword = Descendants<PasswordBox>(login).Single();
            var loginName = Descendants<TextBox>(login).Single();
            loginName.Text = "manager1";
            loginPassword.Password = "UiCheck123!";
            Pump();
            Assert.That(loginVm.Username, Is.EqualTo("manager1"));
            Assert.That(loginVm.Password, Is.EqualTo("UiCheck123!"), "Typing in PasswordBox must update the login ViewModel");
            Assert.That(loginVm.LoginCommand.CanExecute(null), Is.True);
            var loggedIn = false; loginVm.LoggedIn += () => loggedIn = true;
            Wait(loginVm.LoginCommand.ExecuteAsync()); Pump();
            Assert.That(loggedIn, Is.True);
            Assert.That(loginPassword.Password, Is.Empty);
            login.Hide();
            main.Show(); Wait(vm.LoadCommand.ExecuteAsync()); Pump();
            var tabs = Descendants<TabControl>(main).Single();
            tabs.SelectedIndex = 1; Pump();
            vm.Editor.Supplier = supplier; vm.Editor.ExpectedDate = DateTime.Today.AddDays(7);
            Wait(vm.SaveCommand.ExecuteAsync()); Pump();
            Assert.That(vm.Editor.Id, Is.EqualTo(42));
            Assert.That(vm.Editor.Supplier?.Id, Is.EqualTo(1), "Reload must preserve the bound supplier selection");
            Assert.That(vm.Editor.HasErrors, Is.False);
            Assert.That(vm.Products.Count, Is.EqualTo(1));
            vm.ItemEditor.Product = product;
            Assert.That(vm.AddItemCommand.CanExecute(null), Is.True);
            main.Hide();
            VerifyRealDatabaseWorkflow();
            main.Show();
            Assert.That(log.ToString(), Is.Empty, "WPF binding errors");
            // Optional preview keeps only the test window visible; no production authentication bypass.
            if (int.TryParse(Environment.GetEnvironmentVariable("TRADING_UI_PREVIEW_SECONDS"), out var seconds))
            {
                var frame = new DispatcherFrame();
                var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(Math.Clamp(seconds, 1, 60)) };
                timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; }; timer.Start(); Dispatcher.PushFrame(frame);
            }
        }
        finally { main.Close(); login.Close(); PresentationTraceSources.DataBindingSource.Listeners.Remove(listener); }
    }
    private static void VerifyRealDatabaseWorkflow()
    {
        var database = new UiTestDatabase();
        database.SetUpDatabase();
        LoginWindow? login = null;
        MainWindow? main = null;
        try
        {
            var factory = database.Factory;
            var managers = new WarehouseManagerRepository(factory);
            var suppliers = new SupplierRepository(factory);
            var products = new ProductRepository(factory);
            var orders = new SupplyOrderRepository(factory);
            var items = new SupplyOrderItemRepository(factory);
            var manager = managers.GetByUsername("manager1")!;
            manager.PasswordHash = PasswordHasher.Hash("UiDatabase123!");
            managers.Update(manager);
            var session = new UserSession();
            var auth = new AuthService(managers, session);
            var warehouse = new WarehouseService(new ManagerAccess(session),
                new SupplyOrderService(managers, suppliers, products, orders, items),
                products, suppliers, orders, items);
            var loginVm = new LoginViewModel(auth);
            login = new LoginWindow { DataContext = loginVm };
            login.Show(); Pump();
            Descendants<TextBox>(login).Single().Text = "manager1";
            var password = Descendants<PasswordBox>(login).Single();
            password.Password = "incorrect"; Pump();
            Wait(loginVm.LoginCommand.ExecuteAsync()); Pump();
            Assert.That(session.Current, Is.Null);
            Assert.That(loginVm.Message, Does.Contain("Неправильний"));
            password.Password = "UiDatabase123!"; Pump();
            Wait(loginVm.LoginCommand.ExecuteAsync()); Pump();
            Assert.That(session.Current?.ManagerId, Is.EqualTo(1), loginVm.Message);
            Assert.That(password.Password, Is.Empty);
            login.Hide();

            var vm = new MainViewModel(warehouse, session, auth, new AcceptDialog());
            main = new MainWindow { DataContext = vm };
            main.Show(); Wait(vm.LoadCommand.ExecuteAsync()); Pump();
            Assert.That(vm.Inventory, Is.Not.Empty);
            vm.Search = "Sunflower";
            Wait(vm.SearchCommand.ExecuteAsync()); Pump();
            Assert.That(vm.Inventory.Single().ProductName, Is.EqualTo("Sunflower Oil 1L"));
            Descendants<TabControl>(main).Single().SelectedIndex = 1; Pump();
            vm.NewOrderCommand.Execute(null); Pump();
            var supplierBox = Descendants<ComboBox>(main).Single(c => BindingOperations.GetBinding(c, ComboBox.SelectedItemProperty)?.Path.Path == "Supplier");
            supplierBox.SelectedItem = vm.Suppliers.Single(s => s.Id == 1); Pump();
            var dateBox = Descendants<TextBox>(main).Single(c => BindingOperations.GetBinding(c, TextBox.TextProperty)?.Path.Path == "ExpectedDateText");
            dateBox.Text = "31.02.2027"; Pump();
            Assert.That(vm.SaveCommand.CanExecute(null), Is.False);
            dateBox.Text = DateTime.Today.AddDays(7).ToString("dd.MM.yyyy"); Pump();
            Assert.That(vm.SaveCommand.CanExecute(null), Is.True);
            Wait(vm.SaveCommand.ExecuteAsync()); Pump();
            var id = vm.Editor.Id;
            Assert.That(id, Is.GreaterThan(0), vm.Message);
            Assert.That(vm.Editor.Supplier?.Id, Is.EqualTo(1));
            Assert.That(vm.Editor.HasErrors, Is.False);
            var productBox = Descendants<ComboBox>(main).Single(c => BindingOperations.GetBinding(c, ComboBox.SelectedItemProperty)?.Path.Path == "Product");
            productBox.SelectedItem = vm.Products.Single(p => p.Id == 1); Pump();
            var quantityBox = Descendants<TextBox>(main).Single(c => BindingOperations.GetBinding(c, TextBox.TextProperty)?.Path.Path == "Quantity");
            quantityBox.Text = "2"; Pump();
            Wait(vm.AddItemCommand.ExecuteAsync()); Pump();
            Assert.That(vm.Items.Single().QuantityOrdered, Is.EqualTo(2), vm.Message);
            Wait(vm.AddItemCommand.ExecuteAsync()); Pump();
            Assert.That(vm.Message, Does.Contain("уже є"));
            Assert.That(items.GetByOrderId(id).Count, Is.EqualTo(1));
            var statusBox = Descendants<ComboBox>(main).Single(c => BindingOperations.GetBinding(c, ComboBox.SelectedItemProperty)?.Path.Path == "Status");
            statusBox.SelectedItem = "Ordered"; Pump();
            Wait(vm.SaveCommand.ExecuteAsync()); Pump();
            Assert.That(orders.GetById(id)!.Status, Is.EqualTo("Ordered"), vm.Message);
            Assert.That(vm.AddItemCommand.CanExecute(null), Is.False);
            statusBox.SelectedItem = "Delivered"; Pump();
            Wait(vm.SaveCommand.ExecuteAsync()); Pump();
            Assert.That(orders.GetById(id)!.Status, Is.EqualTo("Delivered"), vm.Message);
            Assert.That(vm.SaveCommand.CanExecute(null), Is.False);
            vm.ActiveOnly = false; Wait(vm.LoadCommand.ExecuteAsync()); Pump();
            Assert.That(vm.Orders.Any(o => o.Id == id), Is.True);
            var loggedOut = false; vm.LoggedOut += () => loggedOut = true;
            vm.LogoutCommand.Execute(null); Pump();
            Assert.That(loggedOut, Is.True); Assert.That(session.Current, Is.Null);
        }
        finally
        {
            main?.Close(); login?.Close(); database.TearDownDatabase();
        }
    }

    private sealed class UiTestDatabase : TradingCompany.DAL.Tests.RepositoryTestBase
    {
        public SqlServerConnectionFactory Factory => ConnectionFactory;
    }
    private sealed class AcceptDialog : IDialogService
    {
        public bool Confirm(string message) => true;
    }
    private static IEnumerable<T> Descendants<T>(DependencyObject obj) where T : DependencyObject
    {
        foreach (var child in LogicalTreeHelper.GetChildren(obj).OfType<DependencyObject>())
        { if (child is T match) yield return match; foreach (var descendant in Descendants<T>(child)) yield return descendant; }
    }
    private static void Pump() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
    private static void Wait(Task task)
    {
        var frame = new DispatcherFrame();
        var dispatcher = Dispatcher.CurrentDispatcher;
        task.ContinueWith(_ => dispatcher.BeginInvoke(() => frame.Continue = false), TaskScheduler.Default);
        if (!task.IsCompleted) Dispatcher.PushFrame(frame);
        task.GetAwaiter().GetResult();
    }
}
