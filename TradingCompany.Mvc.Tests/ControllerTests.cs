using System.Security.Claims;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TradingCompany.BL;
using TradingCompany.DTO.Dtos;
using TradingCompany.DTO.Models;
using TradingCompany.Mvc.Controllers;
using TradingCompany.Mvc.Localization;
using TradingCompany.Mvc.Mapping;
using TradingCompany.Mvc.Models;
using TradingCompany.Mvc.Security;
namespace TradingCompany.Mvc.Tests;
internal sealed class TestText:IStringLocalizer<SharedResource>
{
    public LocalizedString this[string name]=>new(name,name);
    public LocalizedString this[string name,params object[] arguments]=>new(name,string.Format(name,arguments));
    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)=>[];
}
internal static class ControllerSetup
{
    public static IMapper Mapper()=>new MapperConfiguration(cfg=>cfg.AddProfile<DtoToViewModelProfile>(),NullLoggerFactory.Instance).CreateMapper();
    public static T Prepare<T>(T controller)where T:Controller
    {
        controller.ControllerContext=new ControllerContext{HttpContext=new DefaultHttpContext{User=new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier,"1"),new Claim(ClaimTypes.Name,"manager1")],"test"))}};
        controller.TempData=new TempDataDictionary(controller.HttpContext,Mock.Of<ITempDataProvider>());
        var url=new Mock<IUrlHelper>();url.Setup(u=>u.IsLocalUrl(It.IsAny<string>())).Returns((string value)=>value.StartsWith('/')&&!value.StartsWith("//"));controller.Url=url.Object;
        return controller;
    }
}
[TestFixture]
public sealed class OrdersControllerTests
{
    private Mock<IOrderWorkflowService> workflow=null!;private Mock<IWarehouseService> warehouse=null!;private OrdersController controller=null!;
    private static OrderDetails Data()=>new(new SupplyOrder{Id=7,ManagerId=1,SupplierId=1,ExpectedDeliveryDate=DateTime.Today.AddDays(7)},new Supplier{Id=1,Name="Supplier"},"Manager",[new(2,"SKU","Product",3,10m)]);
    [SetUp]public void Setup()
    {
        workflow=new();warehouse=new();workflow.Setup(w=>w.Suppliers()).Returns([new Supplier{Id=1,Name="Supplier"}]);workflow.Setup(w=>w.Products(1)).Returns([new Product{Id=2,SupplierId=1,Name="Product"}]);
        workflow.Setup(w=>w.DetailsAsync(7,It.IsAny<CancellationToken>())).ReturnsAsync(Data());
        controller=ControllerSetup.Prepare(new OrdersController(warehouse.Object,workflow.Object,ControllerSetup.Mapper(),NullLogger<OrdersController>.Instance,new TestText()));
    }
    private static OrderEditModel Form()=>new(){SupplierId=1,ExpectedDate=DateTime.Today.AddDays(7),Lines=[new(){ProductId=2,Quantity=3}]};
    [Test]public void MapperConfiguration_IsValid()=>new MapperConfiguration(cfg=>cfg.AddProfile<DtoToViewModelProfile>(),NullLoggerFactory.Instance).AssertConfigurationIsValid();
    [Test]public async Task Index_MapsSupplierNamesAndSearches()
    {
        warehouse.Setup(w=>w.Orders(true)).Returns([Data().Order]);
        var result=(ViewResult)await controller.Index(new(){Search="Supplier"},default);var model=(OrderIndexModel)result.Model!;
        Assert.That(model.Orders.Single().SupplierName,Is.EqualTo("Supplier"));
    }
    [Test]public async Task Create_Valid_UsesBusinessLayerAndRedirects()
    {
        workflow.Setup(w=>w.Save(0,1,It.IsAny<DateTime>(),"",It.IsAny<IReadOnlyList<OrderLineRequest>>())).Returns(42);
        var result=(RedirectToActionResult)await controller.Create(Form(),default);
        Assert.That(result.ActionName,Is.EqualTo("Details"));Assert.That(result.RouteValues!["id"],Is.EqualTo(42));
        Assert.That(controller.TempData["StatusMessage"],Is.EqualTo("OrderCreated"));
    }
    [Test]public async Task Create_InvalidModel_DoesNotSaveAndRefillsOptions()
    {
        var form=Form();controller.ModelState.AddModelError("Lines[0].Quantity","Invalid quantity");
        var result=(ViewResult)await controller.Create(form,default);Assert.That(result.Model,Is.SameAs(form));Assert.That(form.Products.Count,Is.EqualTo(1));
        workflow.Verify(w=>w.Save(It.IsAny<int>(),It.IsAny<int>(),It.IsAny<DateTime>(),It.IsAny<string>(),It.IsAny<IReadOnlyList<OrderLineRequest>>()),Times.Never);
    }
    [Test]public async Task Create_BusinessError_PreservesForm()
    {
        workflow.Setup(w=>w.Save(It.IsAny<int>(),It.IsAny<int>(),It.IsAny<DateTime>(),It.IsAny<string>(),It.IsAny<IReadOnlyList<OrderLineRequest>>())).Throws(new BusinessRuleException("Wrong supplier"));
        var result=(ViewResult)await controller.Create(Form(),default);Assert.That(controller.ModelState.IsValid,Is.False);Assert.That(((OrderEditModel)result.Model!).Lines.Count,Is.EqualTo(1));
    }
    [Test]public async Task Edit_UsesRouteIdAndStoredSupplier()
    {
        var form=Form();form.Id=999;form.SupplierId=999;
        await controller.Edit(7,form,default);
        workflow.Verify(w=>w.Save(7,1,It.IsAny<DateTime>(),"",It.IsAny<IReadOnlyList<OrderLineRequest>>()),Times.Once);
    }
    [TestCase("Details")][TestCase("Edit")][TestCase("Delete")][TestCase("ChangeStatus")]
    public async Task MissingOrder_ReturnsNotFound(string action)
    {
        IActionResult result=action switch{"Details"=>await controller.Details(999,default),"Edit"=>await controller.Edit(999,default),"Delete"=>await controller.Delete(999,default),_=>await controller.ChangeStatus(999,default)};
        Assert.That(result,Is.TypeOf<NotFoundResult>());
    }
    [Test]public async Task Delete_BusinessError_ShowsConfirmationAgain()
    {
        warehouse.Setup(w=>w.DeleteOrder(7)).Throws(new BusinessRuleException("Not a draft"));
        var result=(ViewResult)await controller.DeleteConfirmed(7,default);Assert.That(result.ViewName,Is.EqualTo("Delete"));Assert.That(controller.ModelState.IsValid,Is.False);
    }
    [Test]public async Task Delete_Success_Redirects()=>Assert.That(await controller.DeleteConfirmed(7,default),Is.TypeOf<RedirectToActionResult>());
    [Test]public async Task Status_UsesSeparateBusinessAction()
    {await controller.ChangeStatus(7,new(){Status="Ordered"},default);workflow.Verify(w=>w.ChangeStatus(7,"Ordered"),Times.Once);}
}
[TestFixture]
public sealed class AccountControllerTests
{
    private Mock<IWebAccountService> accounts=null!;private Mock<IWebUserSession> session=null!;private AccountController controller=null!;
    [SetUp]public void Setup(){accounts=new();session=new();controller=ControllerSetup.Prepare(new AccountController(accounts.Object,session.Object,NullLogger<AccountController>.Instance,new TestText()));}
    [Test]public async Task InvalidCredentials_ReturnsFormWithoutCookie()
    {
        var result=await controller.Login(new(){Login="missing",Password="wrong"},default);Assert.That(result,Is.TypeOf<ViewResult>());Assert.That(controller.ModelState.IsValid,Is.False);
        session.Verify(s=>s.SignInAsync(It.IsAny<AccountProfile>(),It.IsAny<bool>()),Times.Never);
    }
    [TestCase("https://evil.example")][TestCase("//evil.example")]
    public async Task Login_RejectsExternalReturnUrl(string returnUrl)
    {
        accounts.Setup(a=>a.ValidateCredentialsAsync("manager1","password",It.IsAny<CancellationToken>())).ReturnsAsync(new AccountProfile(1,"manager1","Manager","m@x.local","WarehouseManager",1,"stamp"));
        var result=await controller.Login(new(){Login="manager1",Password="password",ReturnUrl=returnUrl},default);
        Assert.That(result,Is.TypeOf<RedirectToActionResult>());
    }
    [Test]public async Task Login_LocalReturnUrl_IsKept()
    {
        accounts.Setup(a=>a.ValidateCredentialsAsync(It.IsAny<string>(),It.IsAny<string>(),It.IsAny<CancellationToken>())).ReturnsAsync(new AccountProfile(1,"manager1","Manager","m@x.local","WarehouseManager",1,"stamp"));
        var result=(LocalRedirectResult)await controller.Login(new(){Login="manager1",Password="password",ReturnUrl="/Orders"},default);Assert.That(result.Url,Is.EqualTo("/Orders"));
    }
    [Test]public async Task Register_InvalidModel_DoesNotCreateAccount()
    {
        controller.ModelState.AddModelError("Email","Invalid email");await controller.Register(new(),default);
        accounts.Verify(a=>a.RegisterAsync(It.IsAny<string>(),It.IsAny<string>(),It.IsAny<string>(),It.IsAny<string>(),It.IsAny<CancellationToken>()),Times.Never);
    }
    [Test]public async Task Register_BusinessFailure_IsDisplayed()
    {
        accounts.Setup(a=>a.RegisterAsync(It.IsAny<string>(),It.IsAny<string>(),It.IsAny<string>(),It.IsAny<string>(),It.IsAny<CancellationToken>())).ThrowsAsync(new BusinessRuleException("Already exists"));
        Assert.That(await controller.Register(new(),default),Is.TypeOf<ViewResult>());Assert.That(controller.ModelState.IsValid,Is.False);
    }
    [Test]public async Task Logout_ClearsCookieSession(){await controller.Logout();session.Verify(s=>s.SignOutAsync(),Times.Once);Assert.That(controller.TempData["StatusMessage"],Is.EqualTo("SignedOut"));}
}
[TestFixture]
public sealed class HomeControllerTests
{
    [Test]public void Language_RejectsUnsupportedCulture()
    {var controller=ControllerSetup.Prepare(new HomeController(NullLogger<HomeController>.Instance));Assert.That(controller.SetLanguage("invalid"),Is.TypeOf<BadRequestResult>());}
    [Test]public void Language_SetsCultureCookieAndRejectsExternalRedirect()
    {
        var controller=ControllerSetup.Prepare(new HomeController(NullLogger<HomeController>.Instance));
        Assert.That(controller.SetLanguage("en-US","https://evil.example"),Is.TypeOf<RedirectToActionResult>());
        Assert.That(controller.Response.Headers.SetCookie.ToString(),Does.Contain(".AspNetCore.Culture"));
    }
}
