using System.Windows;
using TradingCompany.ViewModels;
namespace TradingCompany.WPF;
public partial class OrderWorkspaceWindow : Window
{
    public Task InitializationTask { get; private set; } = Task.CompletedTask;
    public OrderWorkspaceWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => { if (DataContext is OrderWorkspaceViewModel vm) { vm.RequestClose += Close; InitializationTask = vm.InitializeCommand.ExecuteAsync(); await InitializationTask; } };
        Closing += (_, e) => { if (DataContext is OrderWorkspaceViewModel vm && !vm.CanClose()) e.Cancel = true; };
    }
}
