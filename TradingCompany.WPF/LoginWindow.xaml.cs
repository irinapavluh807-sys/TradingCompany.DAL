using System.Windows;
using System.Windows.Controls;

namespace TradingCompany.WPF;

// Presentation-only bridge: PasswordBox does not expose a bindable Password property.
public static class PasswordBinding
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
        "Value", typeof(string), typeof(PasswordBinding),
        new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, ValueChanged));

    // The subscription must not depend on ValueChanged: an initially empty binding
    // has the same value as the property default, so that callback is never raised.
    public static readonly DependencyProperty BindPasswordProperty = DependencyProperty.RegisterAttached(
        "BindPassword", typeof(bool), typeof(PasswordBinding), new PropertyMetadata(false, BindingChanged));

    public static string GetValue(DependencyObject obj) => (string)obj.GetValue(ValueProperty);
    public static void SetValue(DependencyObject obj, string value) => obj.SetValue(ValueProperty, value);
    public static bool GetBindPassword(DependencyObject obj) => (bool)obj.GetValue(BindPasswordProperty);
    public static void SetBindPassword(DependencyObject obj, bool value) => obj.SetValue(BindPasswordProperty, value);

    private static void BindingChanged(DependencyObject obj, DependencyPropertyChangedEventArgs args)
    {
        if (obj is not PasswordBox box) return;
        box.PasswordChanged -= PasswordChanged;
        if ((bool)args.NewValue) box.PasswordChanged += PasswordChanged;
    }

    private static void ValueChanged(DependencyObject obj, DependencyPropertyChangedEventArgs args)
    {
        if (obj is not PasswordBox box) return;
        box.PasswordChanged -= PasswordChanged;
        try
        {
            var value = args.NewValue as string ?? "";
            if (box.Password != value) box.Password = value;
        }
        finally
        {
            if (GetBindPassword(box)) box.PasswordChanged += PasswordChanged;
        }
    }

    private static void PasswordChanged(object sender, RoutedEventArgs args)
    {
        var box = (PasswordBox)sender;
        box.SetCurrentValue(ValueProperty, box.Password);
    }
}

public partial class LoginWindow : Window
{
    public LoginWindow() => InitializeComponent();
}
