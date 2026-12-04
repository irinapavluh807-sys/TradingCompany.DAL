using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using TradingCompany.BL;
using TradingCompany.DTO.Models;
namespace TradingCompany.Mvc.Security;
public static class AppRoles { public const string Manager="WarehouseManager"; public const string Viewer="Viewer"; }
public interface IWebUserSession
{
    Task SignInAsync(AccountProfile account,bool rememberMe=false);
    Task SignOutAsync();
}
public sealed class CookieUserSession(IHttpContextAccessor accessor):ICurrentUser,IWebUserSession
{
    private HttpContext Context=>accessor.HttpContext??throw new InvalidOperationException("HTTP request required.");
    public UserIdentity? Current
    {
        get
        {
            var user=Context.User;
            if(user.Identity?.IsAuthenticated!=true)return null;
            _=int.TryParse(user.FindFirstValue("ManagerId"),out var id);
            return new(id,user.FindFirstValue("FullName")??user.Identity.Name??"",user.FindFirstValue(ClaimTypes.Role)??"");
        }
    }
    public Task SignInAsync(AccountProfile account,bool rememberMe=false)
    {
        var claims=new List<Claim> {new(ClaimTypes.NameIdentifier,account.Id.ToString()),new(ClaimTypes.Name,account.Login),
            new("FullName",account.FullName),new(ClaimTypes.Role,account.Role),new("Stamp",account.SecurityStamp)};
        if(account.ManagerId.HasValue)claims.Add(new("ManagerId",account.ManagerId.Value.ToString()));
        return Context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,new ClaimsPrincipal(new ClaimsIdentity(claims,CookieAuthenticationDefaults.AuthenticationScheme)),
            new AuthenticationProperties {IsPersistent=rememberMe,AllowRefresh=true});
    }
    public Task SignOutAsync()=>Context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
}
public sealed class AccountCookieEvents(IWebAccountService accounts):CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var principal=context.Principal;
        if(!int.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier),out var id)){context.RejectPrincipal();return;}
        var account=await accounts.ProfileAsync(id,context.HttpContext.RequestAborted);
        if(account is null||account.SecurityStamp!=principal?.FindFirstValue("Stamp")||account.Role!=principal.FindFirstValue(ClaimTypes.Role)||
            (account.ManagerId?.ToString()??"")!=(principal.FindFirstValue("ManagerId")??""))
        {context.RejectPrincipal();await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);}
    }
}
