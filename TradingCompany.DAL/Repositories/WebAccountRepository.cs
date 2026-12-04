using Microsoft.Data.SqlClient;
using TradingCompany.DAL.Data;
using TradingCompany.DAL.Interfaces;
using TradingCompany.DTO.Models;
namespace TradingCompany.DAL.Repositories;
public sealed class WebAccountRepository(SqlServerConnectionFactory factory) : IWebAccountRepository
{
    public Task<WebAccount?> GetByIdAsync(int id, CancellationToken ct = default) => FindAsync("id", id, ct);
    public Task<WebAccount?> GetByLoginAsync(string login, CancellationToken ct = default) => FindAsync("login", login, ct);
    private async Task<WebAccount?> FindAsync(string column, object value, CancellationToken ct)
    {
        await using var connection=factory.CreateConnection(); await connection.OpenAsync(ct).ConfigureAwait(false);
        await using var command=connection.CreateCommand();
        command.CommandText=$"SELECT id,login,full_name,email,password_hash,role,manager_id,security_stamp FROM dbo.web_accounts WHERE {column}=@value";
        command.Parameters.AddWithValue("@value",value);
        await using var reader=await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
        return await reader.ReadAsync(ct).ConfigureAwait(false) ? new WebAccount {
            Id=reader.GetInt32(0),Login=reader.GetString(1),FullName=reader.GetString(2),Email=reader.GetString(3),
            PasswordHash=reader.GetString(4),Role=reader.GetString(5),ManagerId=reader.IsDBNull(6)?null:reader.GetInt32(6),SecurityStamp=reader.GetString(7)
        }:null;
    }
    public async Task<int> CreateAsync(WebAccount account, CancellationToken ct = default)
    {
        await using var connection=factory.CreateConnection(); await connection.OpenAsync(ct).ConfigureAwait(false);
        await using var command=connection.CreateCommand();
        command.CommandText="""
            INSERT INTO dbo.web_accounts(login,full_name,email,password_hash,role,manager_id,security_stamp)
            VALUES(@login,@name,@email,@hash,@role,@manager,@stamp); SELECT CAST(SCOPE_IDENTITY() AS int);
            """;
        command.Parameters.AddWithValue("@login",account.Login); command.Parameters.AddWithValue("@name",account.FullName);
        command.Parameters.AddWithValue("@email",account.Email); command.Parameters.AddWithValue("@hash",account.PasswordHash);
        command.Parameters.AddWithValue("@role",account.Role); command.Parameters.AddWithValue("@manager",(object?)account.ManagerId??DBNull.Value);
        command.Parameters.AddWithValue("@stamp",account.SecurityStamp);
        try { return Convert.ToInt32(await command.ExecuteScalarAsync(ct).ConfigureAwait(false)); }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { throw new AccountAlreadyExistsException(); }
    }
    public async Task<bool> ChangePasswordAsync(int id,string previousHash,string newHash,string stamp,CancellationToken ct=default)
    {
        await using var connection=factory.CreateConnection(); await connection.OpenAsync(ct).ConfigureAwait(false);
        await using var transaction=(SqlTransaction)await connection.BeginTransactionAsync(ct).ConfigureAwait(false);
        await using var command=connection.CreateCommand(); command.Transaction=transaction;
        command.CommandText="UPDATE dbo.web_accounts SET password_hash=@new,security_stamp=@stamp WHERE id=@id AND password_hash=@old; SELECT @@ROWCOUNT;";
        command.Parameters.AddWithValue("@id",id);command.Parameters.AddWithValue("@old",previousHash);command.Parameters.AddWithValue("@new",newHash);command.Parameters.AddWithValue("@stamp",stamp);
        var changed=Convert.ToInt32(await command.ExecuteScalarAsync(ct).ConfigureAwait(false))==1;
        if(changed)
        {
            command.CommandText="UPDATE m SET password_hash=@new FROM dbo.warehouse_managers m JOIN dbo.web_accounts a ON a.manager_id=m.id WHERE a.id=@id";
            await command.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }
        await transaction.CommitAsync(ct).ConfigureAwait(false); return changed;
    }
}
