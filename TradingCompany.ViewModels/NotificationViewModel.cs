namespace TradingCompany.ViewModels;

public abstract class NotificationViewModel : ViewModelBase
{
    private string message = "";
    private bool isError;
    public string Message
    {
        get => message;
        protected set { Set(ref message, value); Notify(nameof(HasMessage)); }
    }
    public bool HasMessage => !string.IsNullOrWhiteSpace(Message);
    public bool IsError
    {
        get => isError;
        private set { Set(ref isError, value); Notify(nameof(MessageTitle)); }
    }
    public string MessageTitle => IsError ? "Не вдалося виконати дію" : "Готово";
    public RelayCommand DismissMessageCommand { get; }
    protected NotificationViewModel() => DismissMessageCommand = new(ClearMessage);
    protected void ClearMessage() { Message = ""; IsError = false; }
    protected void ShowError(string message) { IsError = true; Message = message; }
    protected void ShowSuccess(string message) { IsError = false; Message = message; }
}
