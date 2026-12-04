using System.Windows;
using TradingCompany.ViewModels;
namespace TradingCompany.WPF;
public partial class OrderStatusWindow : Window
{
    public OrderStatusWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => { if (DataContext is OrderStatusViewModel vm) vm.RequestClose += Close; };
        Closing += (_, e) => { if (DataContext is OrderStatusViewModel vm && vm.IsBusy) e.Cancel = true; };
    }
}
