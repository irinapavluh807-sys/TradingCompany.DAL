using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using Moq;
using TradingCompany.BL;
using TradingCompany.DAL.Data;
using TradingCompany.DAL.Repositories;
using TradingCompany.DTO.Models;
using TradingCompany.ViewModels;
using TradingCompany.WPF;
namespace TradingCompany.WPF.Tests;

[TestFixture, Apartment(ApartmentState.STA)]
public class WindowTests
{
    private static Application? application;
    [Test]
    public void LoginAndOrderWindows_CompleteRealWorkflowWithoutBindingErrors()
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        application ??= new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        application.Resources.MergedDictionaries.Clear();
        application.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/TradingCompany.WPF;component/Styles.xaml", UriKind.Relative) });
        using var log = new StringWriter(); using var listener = new TextWriterTraceListener(log);
        PresentationTraceSources.DataBindingSource.Listeners.Add(listener);
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
        var database = new UiTestDatabase(); database.SetUpDatabase();
        var windows = new List<Window>();
        try
        {
            var factory = database.Factory;
            var managers = new WarehouseManagerRepository(factory); var suppliers = new SupplierRepository(factory);
            var products = new ProductRepository(factory); var orders = new SupplyOrderRepository(factory);
            var items = new SupplyOrderItemRepository(factory);
            var manager = managers.GetByUsername("manager1")!; manager.PasswordHash = PasswordHasher.Hash("UiDatabase123!"); managers.Update(manager);
            var session = new UserSession(); var auth = new AuthService(managers, session);
            var loginVm = new LoginViewModel(auth); var login = new LoginWindow { DataContext = loginVm }; windows.Add(login);
            login.Show(); Pump();
            Logical<TextBox>(login).Single().Text = "manager1";
            var password = Logical<PasswordBox>(login).Single(); password.Password = "wrong"; Pump();
            Wait(loginVm.LoginCommand.ExecuteAsync()); Pump();
            Assert.That(session.Current, Is.Null);
            Assert.That(Visual<TextBlock>(login).Any(t => t.IsVisible && t.Text.Contains("Неправильний")), Is.True);
            password.Password = "UiDatabase123!"; Pump(); Wait(loginVm.LoginCommand.ExecuteAsync()); Pump();
            Assert.That(session.Current?.ManagerId, Is.EqualTo(1)); Assert.That(password.Password, Is.Empty); login.Hide();

            var workflow = new OrderWorkflowService(new ManagerAccess(session), managers, suppliers, products, orders, items, new OrderWorkflowRepository(factory));
            var warehouse = new WarehouseService(new ManagerAccess(session), new SupplyOrderService(managers,suppliers,products,orders,items),products,suppliers,orders,items);
            var mainVm = new MainViewModel(warehouse, session, auth, new AcceptDialog()); var main = new MainWindow { DataContext = mainVm }; windows.Add(main);
            main.Show(); Wait(mainVm.LoadCommand.ExecuteAsync()); Pump();
            Assert.That(mainVm.Inventory, Is.Not.Empty);
            Logical<TabControl>(main).Single().SelectedIndex = 1; Pump();
            var extraId = products.Create(new Product { SupplierId=1,Sku="UI-EXTRA",Name="Додатковий товар",UnitPrice=10,UnitOfMeasure="шт" });
            var createVm = new OrderWorkspaceViewModel(workflow, new AcceptDialog(), managerName: manager.FullName);
            var create = new OrderWorkspaceWindow { DataContext = createVm }; windows.Add(create); create.Show(); Pump(); Wait(create.InitializationTask); Pump();
            BoundCombo(create,"Editor.Supplier").SelectedItem = createVm.Suppliers.Single(s=>s.Id==1); Pump(); Wait(createVm.ProductsTask); Pump();
            var date = BoundText(create,"Editor.ExpectedDateText"); date.Text="31.02.2027"; Pump();
            Assert.That(createVm.Editor.HasErrors, Is.True);
            date.Text=DateTime.Today.AddDays(7).ToString("dd.MM.yyyy"); Pump();
            BoundCombo(create,"ItemEditor.Product").SelectedItem=createVm.Products.Single(p=>p.Id==1);
            BoundText(create,"ItemEditor.Quantity").Text="2"; Pump(); createVm.AddLineCommand.Execute(null); Pump();
            BoundCombo(create,"ItemEditor.Product").SelectedItem=createVm.Products.Single(p=>p.Id==extraId);
            BoundText(create,"ItemEditor.Quantity").Text="3"; Pump(); createVm.AddLineCommand.Execute(null); Pump();
            Assert.That(createVm.Lines.Count, Is.EqualTo(2)); Assert.That(createVm.Total, Is.EqualTo(155m));
            Assert.That(orders.GetAll().Count, Is.EqualTo(25), "The cart must not persist an empty order before Save");
            Wait(createVm.SaveCommand.ExecuteAsync()); Pump();
            var id=orders.GetAll().Max(o=>o.Id); Assert.That(items.GetByOrderId(id).Count, Is.EqualTo(2), createVm.Message);
            Assert.That(createVm.HasUnsavedChanges, Is.False);
            create.Close();

            var detailVm = new OrderWorkspaceViewModel(workflow,new AcceptDialog(),id);
            var detail = new OrderWorkspaceWindow { DataContext=detailVm }; windows.Add(detail); detail.Show(); Pump(); Wait(detail.InitializationTask); Pump();
            Assert.That(detailVm.IsEditing, Is.False); Assert.That(detailVm.Lines.Count, Is.EqualTo(2));
            Assert.That(detailVm.SupplierContact, Does.Contain("@")); Assert.That(detailVm.ManagerName, Is.EqualTo(manager.FullName));
            detailVm.EditCommand.Execute(null); detailVm.Lines.First(l=>l.ProductId==1).Quantity="5";
            Assert.That(detailVm.Total, Is.EqualTo(342.50m)); Wait(detailVm.SaveCommand.ExecuteAsync()); Pump();
            Assert.That(items.GetByOrderId(id).Single(l=>l.ProductId==1).QuantityOrdered, Is.EqualTo(5)); detail.Close();

            var statusVm = new OrderStatusViewModel(workflow,new AcceptDialog(),orders.GetById(id)!);
            var status = new OrderStatusWindow { DataContext=statusVm }; windows.Add(status); status.Show(); Pump();
            statusVm.Selected=statusVm.Options.Single(s=>s.Value=="Ordered"); Wait(statusVm.SaveCommand.ExecuteAsync()); Pump();
            Assert.That(orders.GetById(id)!.Status, Is.EqualTo("Ordered")); Assert.That(status.IsVisible, Is.False);
            workflow.ChangeStatus(id,"Delivered");
            Wait(mainVm.LoadCommand.ExecuteAsync()); Pump();
            Assert.That(mainVm.Orders.Any(o=>o.Id==id), Is.False);
            mainVm.ActiveOnly=false; Wait(mainVm.LoadCommand.ExecuteAsync()); Pump();
            Assert.That(mainVm.OrderSummaries.Single(o=>o.Id==id).SupplierName, Is.EqualTo(suppliers.GetById(1)!.Name));
            mainVm.SelectedSummary=mainVm.OrderSummaries.Single(o=>o.Id==id);
            var requestedId=0; mainVm.OrderDetailsRequested+=value=>requestedId=value;
            mainVm.ViewOrderCommand.Execute(null);
            Assert.That(requestedId,Is.EqualTo(id));
            Assert.That(mainVm.ChangeStatusCommand.CanExecute(null),Is.False);
            var closedVm = new OrderWorkspaceViewModel(workflow,new AcceptDialog(),id);
            var closed=new OrderWorkspaceWindow { DataContext=closedVm }; windows.Add(closed); closed.Show(); Pump(); Wait(closed.InitializationTask); Pump();
            Assert.That(closedVm.CanStartEditing, Is.False); Assert.That(closedVm.StatusName, Is.EqualTo("Доставлено"));
            Assert.That(log.ToString(), Is.Empty, "WPF binding errors");
            if (int.TryParse(Environment.GetEnvironmentVariable("TRADING_UI_PREVIEW_SECONDS"),out var seconds))
            {
                var frame=new DispatcherFrame(); var timer=new DispatcherTimer { Interval=TimeSpan.FromSeconds(Math.Clamp(seconds,1,60)) };
                timer.Tick+=(_,_)=>{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);
            }
        }
        finally
        {
            foreach(var window in windows.AsEnumerable().Reverse()) window.Close();
            database.TearDownDatabase(); PresentationTraceSources.DataBindingSource.Listeners.Remove(listener);
        }
    }
    private static ComboBox BoundCombo(Window window,string path)=>Logical<ComboBox>(window).Single(c=>BindingOperations.GetBinding(c,ComboBox.SelectedItemProperty)?.Path.Path==path);
    private static TextBox BoundText(Window window,string path)=>Logical<TextBox>(window).Single(c=>BindingOperations.GetBinding(c,TextBox.TextProperty)?.Path.Path==path);
    private sealed class UiTestDatabase : TradingCompany.DAL.Tests.RepositoryTestBase { public SqlServerConnectionFactory Factory=>ConnectionFactory; }
    private sealed class AcceptDialog : IDialogService { public bool Confirm(string message)=>true; }
    private static IEnumerable<T> Logical<T>(DependencyObject obj) where T:DependencyObject
    {
        foreach(var child in LogicalTreeHelper.GetChildren(obj).OfType<DependencyObject>())
        { if(child is T match)yield return match;foreach(var descendant in Logical<T>(child))yield return descendant; }
    }
    private static IEnumerable<T> Visual<T>(DependencyObject obj) where T:DependencyObject
    {
        for(var i=0;i<System.Windows.Media.VisualTreeHelper.GetChildrenCount(obj);i++)
        {var child=System.Windows.Media.VisualTreeHelper.GetChild(obj,i);if(child is T match)yield return match;foreach(var descendant in Visual<T>(child))yield return descendant;}
    }
    private static void Pump()=>Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
    private static void Wait(Task task)
    {
        var frame=new DispatcherFrame();var dispatcher=Dispatcher.CurrentDispatcher;
        task.ContinueWith(_=>dispatcher.BeginInvoke(()=>frame.Continue=false),TaskScheduler.Default);
        if(!task.IsCompleted)Dispatcher.PushFrame(frame);task.GetAwaiter().GetResult();
    }
}
