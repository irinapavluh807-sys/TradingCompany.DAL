using System.Net.Mail;
using System.Text.RegularExpressions;
using TradingCompany.DAL.Interfaces;
using TradingCompany.DTO.Models;
namespace TradingCompany.BL;
public interface IWebAccountService
{
    Task<AccountProfile?> ValidateCredentialsAsync(string login,string password,CancellationToken ct=default);
    Task<int> RegisterAsync(string login,string fullName,string email,string password,CancellationToken ct=default);
    Task<AccountProfile?> ProfileAsync(int id,CancellationToken ct=default);
    Task<bool> LoginExistsAsync(string login,CancellationToken ct=default);
    Task ChangePasswordAsync(int id,string currentPassword,string newPassword,CancellationToken ct=default);
}
public sealed class WebAccountService(IWebAccountRepository accounts) : IWebAccountService
{
    public static AccountProfile Profile(WebAccount a)=>new(a.Id,a.Login,a.FullName,a.Email,a.Role,a.ManagerId,a.SecurityStamp);
    public async Task<AccountProfile?> ValidateCredentialsAsync(string login,string password,CancellationToken ct=default)
    {
        if(string.IsNullOrWhiteSpace(login)||login.Length>60||string.IsNullOrEmpty(password)||password.Length>128)return null;
        var account=await accounts.GetByLoginAsync(login.Trim(),ct).ConfigureAwait(false);
        return account is not null && PasswordHasher.Verify(password,account.PasswordHash)?Profile(account):null;
    }
    public async Task<AccountProfile?> ProfileAsync(int id,CancellationToken ct=default)
    {var account=await accounts.GetByIdAsync(id,ct).ConfigureAwait(false);return account is null?null:Profile(account);}
    public async Task<bool> LoginExistsAsync(string login,CancellationToken ct=default)=>await accounts.GetByLoginAsync(login.Trim(),ct).ConfigureAwait(false)is not null;
    private static void ValidatePassword(string password)
    {
        if(password.Length is <8 or >128||!password.Any(char.IsAsciiLetter)||!password.Any(c=>c is >= '0' and <= '9'))
            throw new BusinessRuleException("Пароль повинен мати 8–128 символів, містити латинські літери та цифри.");
    }
    public async Task<int> RegisterAsync(string login,string fullName,string email,string password,CancellationToken ct=default)
    {
        login=login.Trim();fullName=fullName.Trim();email=email.Trim();ValidatePassword(password);
        if(!Regex.IsMatch(login,@"\A[A-Za-z0-9_.-]{3,60}\z")||fullName.Length is <2 or >150||email.Length>254||!MailAddress.TryCreate(email,out var address)||address.Address!=email)
            throw new BusinessRuleException("Перевірте логін, ім'я та електронну пошту.");
        if(await LoginExistsAsync(login,ct).ConfigureAwait(false))throw new BusinessRuleException("Цей логін уже зайнятий.");
        try {return await accounts.CreateAsync(new(){Login=login,FullName=fullName,Email=email,PasswordHash=PasswordHasher.Hash(password),Role="Viewer"},ct).ConfigureAwait(false);}
        catch(AccountAlreadyExistsException){throw new BusinessRuleException("Логін або електронна пошта вже використовуються.");}
    }
    public async Task ChangePasswordAsync(int id,string currentPassword,string newPassword,CancellationToken ct=default)
    {
        ValidatePassword(newPassword);
        var account=await accounts.GetByIdAsync(id,ct).ConfigureAwait(false);
        if(account is null||!PasswordHasher.Verify(currentPassword,account.PasswordHash))throw new BusinessRuleException("Поточний пароль неправильний.");
        if(!await accounts.ChangePasswordAsync(id,account.PasswordHash,PasswordHasher.Hash(newPassword),Guid.NewGuid().ToString("N"),ct).ConfigureAwait(false))
            throw new BusinessRuleException("Обліковий запис змінився. Увійдіть повторно.");
    }
}
