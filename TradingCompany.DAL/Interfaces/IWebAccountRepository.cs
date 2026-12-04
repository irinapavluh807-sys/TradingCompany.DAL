using TradingCompany.DTO.Models;
namespace TradingCompany.DAL.Interfaces;
public sealed class AccountAlreadyExistsException() : Exception("Account login or email already exists.");
public interface IWebAccountRepository
{
    Task<WebAccount?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<WebAccount?> GetByLoginAsync(string login, CancellationToken ct = default);
    Task<int> CreateAsync(WebAccount account, CancellationToken ct = default);
    Task<bool> ChangePasswordAsync(int id, string previousHash, string newHash, string stamp, CancellationToken ct = default);
}
