using System.Diagnostics;
using Microsoft.AspNetCore.Mvc.Filters;
namespace TradingCompany.Mvc.Infrastructure;
public sealed class RequestTimingMiddleware(RequestDelegate next,ILogger<RequestTimingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var start=Stopwatch.GetTimestamp();using var scope=logger.BeginScope(new Dictionary<string,object>{{"RequestId",context.TraceIdentifier}});
        try {await next(context);}
        finally {logger.LogInformation("HTTP {Method} {Path} returned {StatusCode} in {ElapsedMs} ms",context.Request.Method,context.Request.Path.Value,context.Response.StatusCode,Stopwatch.GetElapsedTime(start).TotalMilliseconds);}
    }
}
public sealed class LogInvalidModelStateFilter(ILogger<LogInvalidModelStateFilter> logger):IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        if(!context.ModelState.IsValid)logger.LogInformation("Invalid input in {Action}; fields: {Fields}",context.ActionDescriptor.DisplayName,
            string.Join(",",context.ModelState.Where(p=>p.Value?.Errors.Count>0).Select(p=>p.Key)));
    }
    public void OnActionExecuted(ActionExecutedContext context){}
}
