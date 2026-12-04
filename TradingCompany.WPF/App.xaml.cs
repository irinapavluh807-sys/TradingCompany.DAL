using System.IO;
using System.Text.Json;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using TradingCompany.BL;
using TradingCompany.DAL.Data;
using TradingCompany.DAL.Interfaces;
using TradingCompany.DAL.Repositories;
using TradingCompany.ViewModels;
namespace TradingCompany.WPF;
public partial class App : Application
{
    private ServiceProvider? services;
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        try
        {
            using var settings = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "appsettings.json")));
            var connection = Environment.GetEnvironmentVariable("TRADING_COMPANY_SQLSERVER")
                ?? settings.RootElement.GetProperty("ConnectionStrings").GetProperty("TradingCompany").GetString()!;
            var registrations = new ServiceCollection();
            registrations.AddSingleton(new SqlServerConnectionFactory(connection));
            registrations.AddSingleton<DatabaseInitializer>();
            registrations.AddSingleton<IWarehouseManagerRepository, WarehouseManagerRepository>();
            registrations.AddSingleton<ISupplierRepository, SupplierRepository>();
            registrations.AddSingleton<IProductRepository, ProductRepository>();
            registrations.AddSingleton<ISupplyOrderRepository, SupplyOrderRepository>();
            registrations.AddSingleton<ISupplyOrderItemRepository, SupplyOrderItemRepository>();
            registrations.AddSingleton<IWarehouseStockRepository, WarehouseStockRepository>();
            registrations.AddSingleton<IUserSession, UserSession>();
            registrations.AddSingleton<ICurrentUser>(sp => sp.GetRequiredService<IUserSession>());
            registrations.AddSingleton<IAuthService, AuthService>();
            registrations.AddSingleton<ManagerAccess>();
            registrations.AddTransient<ISupplyOrderService, SupplyOrderService>();
            registrations.AddTransient<IWarehouseService, WarehouseService>();
            registrations.AddTransient<IOrderWorkflowRepository, OrderWorkflowRepository>();
            registrations.AddTransient<IOrderWorkflowService, OrderWorkflowService>();
            registrations.AddSingleton<IDialogService, WpfDialogService>();
            registrations.AddTransient<LoginViewModel>(); registrations.AddTransient<MainViewModel>();
            services = registrations.BuildServiceProvider();
            var splash = new Window { Title = "Trading Company", Width = 420, Height = 140,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Content = new System.Windows.Controls.TextBlock { Text = "Підготовка бази даних…", Margin = new Thickness(25) } };
            splash.Show();
            try
            {
                await Task.Run(() => {
                    services.GetRequiredService<DatabaseInitializer>().Initialize();
                    // Upgrade only the known legacy seed marker; real passwords are never reset.
                    var managers = services.GetRequiredService<IWarehouseManagerRepository>();
                    foreach (var manager in managers.GetAll().Where(m => m.PasswordHash == "demo-password-hash"))
                    { manager.PasswordHash = PasswordHasher.Hash("Manager123!"); managers.Update(manager); }
                });
                ShowLogin();
                ShutdownMode = ShutdownMode.OnLastWindowClose;
            }
            finally { splash.Close(); }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не вдалося запустити застосунок. Перевірте SQL Server та appsettings.json.\n\n{ex.Message}", "Trading Company", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
    private void ShowLogin()
    {
        var vm = services!.GetRequiredService<LoginViewModel>();
        var window = new LoginWindow { DataContext = vm }; MainWindow = window;
        vm.LoggedIn += () => { ShowMain(); window.Close(); };
        window.Show();
    }
    private void ShowMain()
    {
        var vm = services!.GetRequiredService<MainViewModel>();
        var window = new MainWindow { DataContext = vm }; MainWindow = window;
        window.Loaded += async (_, _) => await vm.LoadCommand.ExecuteAsync();
        void ShowOrder(int id)
        {
            var workspace = new OrderWorkspaceViewModel(services!.GetRequiredService<IOrderWorkflowService>(), services!.GetRequiredService<IDialogService>(), id, vm.UserName);
            var dialog = new OrderWorkspaceWindow { Owner = window, DataContext = workspace };
            dialog.ShowDialog();
        }
        vm.NewOrderRequested += async () => { ShowOrder(0); await vm.LoadCommand.ExecuteAsync(); };
        vm.OrderDetailsRequested += async id => { ShowOrder(id); await vm.LoadCommand.ExecuteAsync(); };
        vm.StatusChangeRequested += async order => {
            var status = new OrderStatusViewModel(services!.GetRequiredService<IOrderWorkflowService>(), services!.GetRequiredService<IDialogService>(), order);
            new OrderStatusWindow { Owner = window, DataContext = status }.ShowDialog();
            await vm.LoadCommand.ExecuteAsync();
        };
        window.Closing += (_, args) => { if (vm.IsBusy) args.Cancel = true; };
        vm.LoggedOut += () => { ShowLogin(); window.Close(); };
        window.Show();
    }
    protected override void OnExit(ExitEventArgs e) { services?.Dispose(); base.OnExit(e); }
}
public sealed class WpfDialogService : IDialogService
{
    public bool Confirm(string message) => MessageBox.Show(message, "Підтвердження", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
}
