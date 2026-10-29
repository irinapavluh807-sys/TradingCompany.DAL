using TradingCompany.BL;
namespace TradingCompany.ViewModels;
public sealed class LoginViewModel : ViewModelBase
{
    private string username = "", password = "", message = "";
    private bool busy;
    public string Username { get => username; set { Set(ref username, value); Validate(); } }
    public string Password { get => password; set { Set(ref password, value); Validate(); } }
    public string Message { get => message; private set => Set(ref message, value); }
    public bool IsBusy { get => busy; private set { Set(ref busy, value); Notify(nameof(CanEdit)); LoginCommand.Refresh(); } }
    public bool CanEdit => !IsBusy;
    public AsyncRelayCommand LoginCommand { get; }
    public event Action? LoggedIn;
    private void Validate()
    {
        Error(nameof(Username), string.IsNullOrWhiteSpace(Username) || Username.Length > 60 ? "Логін обов'язковий, до 60 символів." : null);
        Error(nameof(Password), string.IsNullOrEmpty(Password) || Password.Length > 128 ? "Пароль обов'язковий, до 128 символів." : null);
        LoginCommand.Refresh();
    }
    public LoginViewModel(IAuthService auth)
    {
        LoginCommand = new(async () => {
            Validate(); if (HasErrors) return;
            IsBusy = true; Message = "";
            try { await Task.Run(() => auth.Login(Username, Password)); Password = ""; LoggedIn?.Invoke(); }
            catch (BusinessRuleException ex) { Message = ex.Message; }
            catch (Exception) { Message = "Не вдалося підключитися до бази даних. Перевірте налаштування SQL Server."; }
            finally { IsBusy = false; }
        }, () => !IsBusy && !HasErrors);
        Validate();
    }
}
