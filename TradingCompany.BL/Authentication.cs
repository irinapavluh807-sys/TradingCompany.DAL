using System.Security.Cryptography;
using TradingCompany.DAL.Interfaces;
namespace TradingCompany.BL;
public sealed record UserIdentity(int ManagerId, string Name, string Role);
public interface ICurrentUser { UserIdentity? Current { get; } }
public interface IUserSession : ICurrentUser { void SignIn(UserIdentity user); void SignOut(); }
public sealed class UserSession : IUserSession
{
    public UserIdentity? Current { get; private set; }
    public void SignIn(UserIdentity user) => Current = user;
    public void SignOut() => Current = null;
}
public static class PasswordHasher
{
    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 210000, HashAlgorithmName.SHA256, 32);
        return $"210000.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }
    public static bool Verify(string password, string encoded)
    {
        try {
            var parts = encoded.Split('.');
            if (parts.Length != 3 || parts[0] != "210000") return false;
            var salt = Convert.FromBase64String(parts[1]);
            var expected = Convert.FromBase64String(parts[2]);
            return salt.Length == 16 && expected.Length == 32 && CryptographicOperations.FixedTimeEquals(expected,
                Rfc2898DeriveBytes.Pbkdf2(password, salt, 210000, HashAlgorithmName.SHA256, 32));
        } catch (FormatException) { return false; }
    }
}
public readonly record struct LoginAttempt(bool Succeeded, string? Error = null);
public interface IAuthService { void Login(string username, string password); LoginAttempt TryLogin(string username, string password); void Logout(); }
public sealed class AuthService(IWarehouseManagerRepository managers, IUserSession session) : IAuthService
{
    public void Login(string username, string password)
    {
        var result = TryLogin(username, password);
        if (!result.Succeeded) throw new BusinessRuleException(result.Error!);
    }
    public LoginAttempt TryLogin(string username, string password)
    {
        session.SignOut();
        if (string.IsNullOrWhiteSpace(username) || username.Length > 60 || string.IsNullOrEmpty(password) || password.Length > 128)
            return new(false, "Введіть логін (до 60 символів) і пароль (до 128 символів).");
        var manager = managers.GetByUsername(username.Trim());
        if (manager is null || !PasswordHasher.Verify(password, manager.PasswordHash))
            return new(false, "Неправильний логін або пароль. Перевірте введені дані та спробуйте ще раз.");
        session.SignIn(new(manager.Id, manager.FullName, "WarehouseManager"));
        return new(true);
    }
    public void Logout() => session.SignOut();
}
public sealed class ManagerAccess(ICurrentUser session)
{
    public int RequireManager()
    {
        if (session.Current is not { Role: "WarehouseManager", ManagerId: > 0 } user)
            throw new BusinessRuleException("Потрібен вхід з роллю завідувача складу.");
        return user.ManagerId;
    }
}
