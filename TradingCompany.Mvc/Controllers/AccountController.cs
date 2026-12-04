using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using TradingCompany.BL;
using TradingCompany.Mvc.Localization;
using TradingCompany.Mvc.Models;
using TradingCompany.Mvc.Security;
namespace TradingCompany.Mvc.Controllers;
[Authorize]
public sealed class AccountController(IWebAccountService accounts,IWebUserSession session,ILogger<AccountController> logger,IStringLocalizer<SharedResource> text):Controller
{
    [AllowAnonymous,HttpGet]public IActionResult Login(string? returnUrl=null)=>View(new LoginModel{ReturnUrl=returnUrl});
    [AllowAnonymous,HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginModel model,CancellationToken ct)
    {
        if(!ModelState.IsValid)return View(model);
        var account=await accounts.ValidateCredentialsAsync(model.Login,model.Password,ct);
        if(account is null){logger.LogWarning("Unsuccessful login");ModelState.AddModelError("",text["InvalidCredentials"]);return View(model);}
        await session.SignInAsync(account,model.RememberMe);logger.LogInformation("Account {AccountId} signed in",account.Id);
        TempData["StatusMessage"]=text["SignedIn"].Value;
        return !string.IsNullOrWhiteSpace(model.ReturnUrl)&&Url.IsLocalUrl(model.ReturnUrl)?LocalRedirect(model.ReturnUrl):RedirectToAction("Index","Home");
    }
    [AllowAnonymous,HttpGet]public IActionResult Register()=>View(new RegisterModel());
    [AllowAnonymous,HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterModel model,CancellationToken ct)
    {
        if(!ModelState.IsValid)return View(model);
        try
        {
            var id=await accounts.RegisterAsync(model.Login,model.FullName,model.Email,model.Password,ct);
            logger.LogInformation("Account {AccountId} registered with restricted privileges",id);
            TempData["StatusMessage"]=text["Registered"].Value;return RedirectToAction(nameof(Login));
        }
        catch(BusinessRuleException ex){ModelState.AddModelError("",ex.Message);return View(model);}
    }
    [AllowAnonymous,HttpGet]public async Task<IActionResult> CheckLogin(string login,CancellationToken ct)=>Json(!string.IsNullOrWhiteSpace(login)&&!await accounts.LoginExistsAsync(login,ct));
    [HttpPost,ValidateAntiForgeryToken]public async Task<IActionResult> Logout()
    {
        logger.LogInformation("Account {AccountId} signed out",User.FindFirstValue(ClaimTypes.NameIdentifier));await session.SignOutAsync();
        TempData["StatusMessage"]=text["SignedOut"].Value;return RedirectToAction("Index","Home");
    }
    [HttpGet]public async Task<IActionResult> Profile(CancellationToken ct)
    {
        if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var id))return Challenge();
        var profile=await accounts.ProfileAsync(id,ct);return profile is null?NotFound():View(profile);
    }
    [HttpGet]public IActionResult ChangePassword()=>View(new ChangePasswordModel());
    [HttpPost,ValidateAntiForgeryToken]public async Task<IActionResult> ChangePassword(ChangePasswordModel model,CancellationToken ct)
    {
        if(!ModelState.IsValid)return View(model);
        if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var id))return Challenge();
        try
        {
            await accounts.ChangePasswordAsync(id,model.CurrentPassword,model.NewPassword,ct);
            await session.SignOutAsync();logger.LogInformation("Password changed for account {AccountId}",id);
            TempData["StatusMessage"]=text["PasswordChanged"].Value;return RedirectToAction(nameof(Login));
        }
        catch(BusinessRuleException ex){ModelState.AddModelError("",ex.Message);return View(model);}
    }
    [AllowAnonymous,HttpGet]public IActionResult AccessDenied(){Response.StatusCode=403;return View();}
}
