using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using TradingCompany.Mvc.Localization;
using TradingCompany.Mvc.Models;
namespace TradingCompany.Mvc.Controllers;
[AllowAnonymous]
public sealed class HomeController(ILogger<HomeController> logger):Controller
{
    public IActionResult Index()=>View();
    public IActionResult About()=>View();
    [HttpGet,HttpPost,IgnoreAntiforgeryToken,ResponseCache(Duration=0,Location=ResponseCacheLocation.None,NoStore=true)]
    public IActionResult Error()
    {
        var requestId=Activity.Current?.Id??HttpContext.TraceIdentifier;
        var error=HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        if(error is not null)logger.LogError(error.Error,"Request {RequestId} failed on {Path}",requestId,error.Path);
        Response.StatusCode=500;return View(new ErrorViewModel{RequestId=requestId});
    }
    [HttpGet,HttpPost,IgnoreAntiforgeryToken]
    public new IActionResult StatusCode(int code)
    {
        if(code<400||code>599)code=404;
        var feature=HttpContext.Features.Get<IStatusCodeReExecuteFeature>();
        Response.StatusCode=code;return View(new StatusPageModel(code,feature?.OriginalPath??Request.Path.Value??"",HttpContext.TraceIdentifier));
    }
    [HttpPost,ValidateAntiForgeryToken]
    public IActionResult SetLanguage(string culture,string? returnUrl=null)
    {
        if(!AppCultures.Supported.Contains(culture))return BadRequest();
        Response.Cookies.Append(CookieRequestCultureProvider.DefaultCookieName,CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
            new CookieOptions{Expires=DateTimeOffset.UtcNow.AddYears(1),HttpOnly=true,Secure=Request.IsHttps,SameSite=SameSiteMode.Lax,IsEssential=true});
        return !string.IsNullOrEmpty(returnUrl)&&Url.IsLocalUrl(returnUrl)?LocalRedirect(returnUrl):RedirectToAction(nameof(Index));
    }
}
