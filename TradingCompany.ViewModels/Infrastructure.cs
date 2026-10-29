using System.Collections;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
namespace TradingCompany.ViewModels;
public abstract class ViewModelBase : INotifyPropertyChanged, INotifyDataErrorInfo
{
    private readonly Dictionary<string, string[]> errors = new();
    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;
    public bool HasErrors => errors.Count != 0;
    public IEnumerable GetErrors(string? propertyName) => propertyName is null ? errors.Values.SelectMany(e => e) : errors.GetValueOrDefault(propertyName, []);
    protected void Error(string name, string? error)
    {
        if (error is null) errors.Remove(name); else errors[name] = [error];
        ErrorsChanged?.Invoke(this, new(name)); Notify(nameof(HasErrors));
    }
    protected void Notify([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new(name));
    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value; Notify(name); return true;
    }
}
public sealed class RelayCommand(Action execute, Func<bool>? canExecute = null) : ICommand
{
    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => canExecute?.Invoke() ?? true;
    public void Execute(object? parameter) { if (CanExecute(parameter)) execute(); }
    public void Refresh() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
public sealed class AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null) : ICommand
{
    public bool IsRunning { get; private set; }
    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => !IsRunning && (canExecute?.Invoke() ?? true);
    public async Task ExecuteAsync()
    {
        if (!CanExecute(null)) return;
        IsRunning = true; Refresh();
        try { await execute(); } finally { IsRunning = false; Refresh(); }
    }
    public async void Execute(object? parameter) => await ExecuteAsync();
    public void Refresh() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
public interface IDialogService { bool Confirm(string message); }
