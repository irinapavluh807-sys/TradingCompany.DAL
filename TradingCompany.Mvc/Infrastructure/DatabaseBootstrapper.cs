using TradingCompany.BL;
using TradingCompany.DAL.Data;
using TradingCompany.DAL.Interfaces;
using TradingCompany.DTO.Models;
namespace TradingCompany.Mvc.Infrastructure;
public static class DatabaseBootstrapper
{
    public static async Task InitializeAsync(IServiceProvider services,IConfiguration configuration)
    {
        using var scope=services.CreateScope();var provider=scope.ServiceProvider;
        provider.GetRequiredService<DatabaseInitializer>().Initialize();
        if(!configuration.GetValue<bool>("DemoAccounts:Enabled"))return;
        var managers=provider.GetRequiredService<IWarehouseManagerRepository>();var accounts=provider.GetRequiredService<IWebAccountRepository>();
        foreach(var manager in managers.GetAll().Where(m=>m.Username.StartsWith("manager",StringComparison.Ordinal)))
        {
            if(await accounts.GetByLoginAsync(manager.Username)is not null)continue;
            if(manager.PasswordHash=="demo-password-hash"){manager.PasswordHash=PasswordHasher.Hash("Manager123!");managers.Update(manager);}
            await accounts.CreateAsync(new WebAccount {Login=manager.Username,FullName=manager.FullName,Email=manager.Email,
                PasswordHash=manager.PasswordHash,Role="WarehouseManager",ManagerId=manager.Id});
        }
        if(await accounts.GetByLoginAsync("viewer")is null)
            await accounts.CreateAsync(new WebAccount {Login="viewer",FullName="Користувач без прав завідувача",Email="viewer@trading.local",PasswordHash=PasswordHasher.Hash("Viewer123!")});
    }
}
