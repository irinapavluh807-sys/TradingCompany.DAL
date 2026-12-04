using TradingCompany.BL;
namespace TradingCompany.ViewModels;
public sealed class LoginViewModel : NotificationViewModel
{
    private string username = "", password = "";
    private bool busy;
    public string Username { get => username; set { Set(ref username, value); Validate(); } }
    public string Password { get => password; set { Set(ref password, value); Validate(); } }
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
            IsBusy = true; ClearMessage();
            try
            {
                var username = Username; var password = Password;
                var result = await Task.Run(() => auth.TryLogin(username, password));
                if (!result.Succeeded) { ShowError(result.Error ?? "Не вдалося увійти. Спробуйте ще раз."); return; }
                Password = ""; LoggedIn?.Invoke();
            }
            catch (BusinessRuleException ex) { ShowError(ex.Message); }
            catch (Exception) { ShowError("Не вдалося підключитися до бази даних. Перевірте налаштування SQL Server і повторіть вхід. Введені дані збережено."); }
            finally { IsBusy = false; }
        }, () => !IsBusy && !HasErrors);
        Validate();
    }
}
