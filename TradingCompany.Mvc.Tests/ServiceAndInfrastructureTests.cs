using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using Moq;
using TradingCompany.BL;
using TradingCompany.DAL.Interfaces;
using TradingCompany.DTO.Models;
using TradingCompany.Mvc.Infrastructure;
using TradingCompany.Mvc.Models;
namespace TradingCompany.Mvc.Tests;
[TestFixture]
public sealed class WebAccountServiceTests
{
    private Mock<IWebAccountRepository> repository=null!;private WebAccountService service=null!;
    [SetUp]public void Setup(){repository=new();service=new(repository.Object);}
    [Test]public async Task Credentials_AreValidatedWithoutMutatingWpfSession()
    {
        repository.Setup(r=>r.GetByLoginAsync("user",It.IsAny<CancellationToken>())).ReturnsAsync(new WebAccount{Id=1,Login="user",PasswordHash=PasswordHasher.Hash("Password123!")});
        var result=await service.ValidateCredentialsAsync(" user ","Password123!");Assert.That(result!.Login,Is.EqualTo("user"));
        Assert.That(await service.ValidateCredentialsAsync("user","bad"),Is.Null);
    }
    [TestCase("")][TestCase("short")][TestCase("onlyletterspassword")]
    public void Register_InvalidPassword_DoesNotWrite(string password)
    {
        Assert.ThrowsAsync<BusinessRuleException>(()=>service.RegisterAsync("user","Test User","user@test.local",password));
        repository.Verify(r=>r.CreateAsync(It.IsAny<WebAccount>(),It.IsAny<CancellationToken>()),Times.Never);
    }
    [Test]public async Task Register_AlwaysCreatesViewerWithSaltedPassword()
    {
        await service.RegisterAsync(" user "," Test User ","user@test.local","Password123!");
        repository.Verify(r=>r.CreateAsync(It.Is<WebAccount>(a=>a.Role=="Viewer"&&a.ManagerId==null&&a.Login=="user"&&a.FullName=="Test User"&&a.PasswordHash!="Password123!"),It.IsAny<CancellationToken>()),Times.Once);
    }
    [Test]public void Register_DuplicateLogin_IsRejected()
    {
        repository.Setup(r=>r.GetByLoginAsync("user",It.IsAny<CancellationToken>())).ReturnsAsync(new WebAccount());
        Assert.ThrowsAsync<BusinessRuleException>(()=>service.RegisterAsync("user","Test User","user@test.local","Password123!"));
    }
    [Test]public async Task PasswordChange_RequiresCurrentPasswordAndChangesStamp()
    {
        var hash=PasswordHasher.Hash("OldPassword1");repository.Setup(r=>r.GetByIdAsync(1,It.IsAny<CancellationToken>())).ReturnsAsync(new WebAccount{Id=1,PasswordHash=hash,SecurityStamp="old"});
        Assert.ThrowsAsync<BusinessRuleException>(()=>service.ChangePasswordAsync(1,"wrong","NewPassword2"));
        repository.Setup(r=>r.ChangePasswordAsync(1,hash,It.IsAny<string>(),It.IsAny<string>(),It.IsAny<CancellationToken>())).ReturnsAsync(true);
        await service.ChangePasswordAsync(1,"OldPassword1","NewPassword2");
        repository.Verify(r=>r.ChangePasswordAsync(1,hash,It.Is<string>(h=>h!=hash),It.Is<string>(s=>s!="old"),It.IsAny<CancellationToken>()),Times.Once);
    }
    [Test]public void Cancellation_IsPassedToDal()
    {
        using var cts=new CancellationTokenSource();cts.Cancel();
        repository.Setup(r=>r.GetByLoginAsync("user",cts.Token)).ThrowsAsync(new OperationCanceledException(cts.Token));
        Assert.ThrowsAsync<OperationCanceledException>(()=>service.ValidateCredentialsAsync("user","password1",cts.Token));
    }
}
internal sealed class CapturingLogger<T>:ILogger<T>
{
    public List<string> Messages{get;}=[];
    public IDisposable? BeginScope<TState>(TState state)where TState:notnull=>null;
    public bool IsEnabled(LogLevel logLevel)=>true;
    public void Log<TState>(LogLevel level,EventId id,TState state,Exception? exception,Func<TState,Exception?,string> formatter)=>Messages.Add(formatter(state,exception));
}
[TestFixture]
public sealed class InfrastructureTests
{
    [Test]public async Task TimingMiddleware_LogsStatusEvenWhenNextThrows()
    {
        var logger=new CapturingLogger<RequestTimingMiddleware>();var context=new DefaultHttpContext();context.Request.Method="POST";context.Request.Path="/Orders/Create";
        var middleware=new RequestTimingMiddleware(_=>throw new InvalidOperationException(),logger);
        Assert.ThrowsAsync<InvalidOperationException>(()=>middleware.InvokeAsync(context));
        Assert.That(logger.Messages.Single(),Does.Contain("POST").And.Contain("/Orders/Create"));
        var normal=new RequestTimingMiddleware(c=>{c.Response.StatusCode=201;return Task.CompletedTask;},logger);await normal.InvokeAsync(context);
        Assert.That(logger.Messages.Last(),Does.Contain("201"));
    }
    [Test]public void InvalidModelFilter_LogsOnlyFieldNamesAndNeverValues()
    {
        var logger=new CapturingLogger<LogInvalidModelStateFilter>();var state=new Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary();
        state.SetModelValue("Password","PRIVATE_PASSWORD","PRIVATE_PASSWORD");state.AddModelError("Password","Invalid");
        var action=new ActionContext(new DefaultHttpContext(),new RouteData(),new ActionDescriptor(),state);
        var context=new ActionExecutingContext(action,[],new Dictionary<string,object?>(),new object());
        new LogInvalidModelStateFilter(logger).OnActionExecuting(context);
        Assert.That(logger.Messages.Single(),Does.Contain("Password").And.Not.Contain("PRIVATE_PASSWORD"));
    }
    [Test]public void DeliveryDateAttribute_RejectsPastNewOrder()
    {
        var attribute=new DeliveryDateAttribute();var model=new OrderEditModel{ExpectedDate=DateTime.Today.AddDays(-1)};
        Assert.That(attribute.GetValidationResult(model.ExpectedDate,new ValidationContext(model)),Is.Not.Null);
        model.ExpectedDate=DateTime.Today.AddDays(1);Assert.That(attribute.GetValidationResult(model.ExpectedDate,new ValidationContext(model)),Is.Null);
    }
    [Test]public void OrderForm_RejectsDuplicateProducts()
    {
        var form=new OrderEditModel{Lines=[new(){ProductId=1,Quantity=1},new(){ProductId=1,Quantity=2}]};
        Assert.That(form.Validate(new ValidationContext(form)),Is.Not.Empty);
    }
}
