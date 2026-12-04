using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TradingCompany.BL;
using TradingCompany.DAL.Data;
using TradingCompany.DAL.Repositories;
using TradingCompany.DTO.Models;
namespace TradingCompany.Mvc.Tests;
[TestFixture]
public sealed class HttpWorkflowTests:TradingCompany.DAL.Tests.RepositoryTestBase
{
    private WebApplicationFactory<Program> factory=null!;
    private HttpClient client=null!;
    [SetUp]public void StartWeb()
    {
        factory=new WebApplicationFactory<Program>().WithWebHostBuilder(builder=>{
            builder.UseEnvironment("Development");
            builder.ConfigureServices(services=>{
                services.RemoveAll<SqlServerConnectionFactory>();services.AddSingleton(ConnectionFactory);
            });
        });
        client=NewClient();
    }
    private HttpClient NewClient()=>factory.CreateClient(new(){AllowAutoRedirect=false,HandleCookies=true,BaseAddress=new Uri("https://localhost")});
    [TearDown]public void StopWeb(){client.Dispose();factory.Dispose();}
    private static async Task<Dictionary<string,string>> Token(HttpClient http,string page,Dictionary<string,string>? fields=null)
    {
        var response=await http.GetAsync(page);Assert.That(response.StatusCode,Is.EqualTo(HttpStatusCode.OK),await response.Content.ReadAsStringAsync());
        var html=await response.Content.ReadAsStringAsync();
        var match=Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.That(match.Success,Is.True,"Antiforgery token not found");
        fields??=new();fields["__RequestVerificationToken"]=WebUtility.HtmlDecode(match.Groups[1].Value);return fields;
    }
    private static async Task<HttpResponseMessage> Login(HttpClient http,string login="manager1",string password="Manager123!",string? returnUrl=null)
    {
        var fields=await Token(http,"/Account/Login",new(){{"Login",login},{"Password",password},{"ReturnUrl",returnUrl??""}});
        return await http.PostAsync("/Account/Login",new FormUrlEncodedContent(fields));
    }
    [Test]public async Task Anonymous_IsRedirectedToLogin_AndCatalogIsPublic()
    {
        Assert.That((await client.GetAsync("/Catalog")).StatusCode,Is.EqualTo(HttpStatusCode.OK));
        var response=await client.GetAsync("/Orders");Assert.That(response.StatusCode,Is.EqualTo(HttpStatusCode.Redirect));Assert.That(response.Headers.Location!.OriginalString,Does.Contain("/Account/Login"));
    }
    [Test]public async Task Viewer_CanLoginButCannotAccessManagerEndpoints()
    {
        Assert.That((await Login(client,"viewer","Viewer123!")).StatusCode,Is.EqualTo(HttpStatusCode.Redirect));
        var response=await client.GetAsync("/Orders/Create");Assert.That(response.StatusCode,Is.EqualTo(HttpStatusCode.Redirect));Assert.That(response.Headers.Location!.OriginalString,Does.Contain("/Account/AccessDenied"));
        Assert.That((await client.GetAsync("/Account/AccessDenied")).StatusCode,Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await client.GetAsync("/Account/Profile")).StatusCode,Is.EqualTo(HttpStatusCode.OK));
    }
    [Test]public async Task ManagerAndViewer_CookiesAreIndependent()
    {
        using var viewer=NewClient();await Login(client);await Login(viewer,"viewer","Viewer123!");
        Assert.That((await client.GetAsync("/Orders")).StatusCode,Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await viewer.GetAsync("/Orders")).Headers.Location!.OriginalString,Does.Contain("AccessDenied"));
    }
    [Test]public async Task PostWithoutAntiforgeryToken_IsRejected()
    {
        await Login(client);
        var response=await client.PostAsync("/Orders/Create",new FormUrlEncodedContent(new Dictionary<string,string>{{"SupplierId","1"}}));
        Assert.That(response.StatusCode,Is.EqualTo(HttpStatusCode.BadRequest));
    }
    [Test]public async Task InvalidPassword_ShowsErrorWithoutIssuingAuthCookie()
    {
        var response=await Login(client,"manager1","wrong");Assert.That(response.StatusCode,Is.EqualTo(HttpStatusCode.OK));
        var html=WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());Assert.That(html,Does.Contain("Неправильний логін або пароль"));
        Assert.That(response.Headers.TryGetValues("Set-Cookie",out var cookies)&&cookies.Any(c=>c.StartsWith("TradingCompany.Auth=")),Is.False);
    }
    [Test]public async Task Registration_CannotOverpostManagerRole_AndDuplicateIsRejected()
    {
        var fields=await Token(client,"/Account/Register",new(){{"Login","new_viewer"},{"FullName","Test Viewer"},{"Email","new@trading.local"},{"Password","Viewer123!"},{"ConfirmPassword","Viewer123!"},{"Role","WarehouseManager"},{"ManagerId","1"}});
        var response=await client.PostAsync("/Account/Register",new FormUrlEncodedContent(fields));
        Assert.That(response.StatusCode,Is.EqualTo(HttpStatusCode.Redirect),WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()));
        var account=await new WebAccountRepository(ConnectionFactory).GetByLoginAsync("new_viewer");
        Assert.That(account!.Role,Is.EqualTo("Viewer"));Assert.That(account.ManagerId,Is.Null);Assert.That(account.PasswordHash,Is.Not.EqualTo("Viewer123!"));
        Assert.That(await client.GetStringAsync("/Account/CheckLogin?login=new_viewer"),Is.EqualTo("false"));
    }
    [Test]public async Task FullOrderCrud_BindsCartAndProtectsOwnerAndCanonicalSupplier()
    {
        await Login(client);
        var fields=await Token(client,"/Orders/Create",new(){{"SupplierId","1"},{"ExpectedDate",DateTime.Today.AddDays(7).ToString("yyyy-MM-dd")},{"Notes","web workflow"},{"Lines[0].ProductId","1"},{"Lines[0].Quantity","3"},{"ManagerId","2"},{"Status","Delivered"}});
        var created=await client.PostAsync("/Orders/Create",new FormUrlEncodedContent(fields));
        Assert.That(created.StatusCode,Is.EqualTo(HttpStatusCode.Redirect),WebUtility.HtmlDecode(await created.Content.ReadAsStringAsync()));
        var id=int.Parse(created.Headers.Location!.OriginalString.Split('/').Last());
        var orders=new SupplyOrderRepository(ConnectionFactory);var items=new SupplyOrderItemRepository(ConnectionFactory);
        Assert.That(orders.GetById(id)!.ManagerId,Is.EqualTo(1));Assert.That(orders.GetById(id)!.Status,Is.EqualTo("Draft"));
        Assert.That(items.GetByOrderId(id).Single().QuantityOrdered,Is.EqualTo(3));
        var details=await client.GetAsync($"/Orders/Details/{id}");Assert.That(details.StatusCode,Is.EqualTo(HttpStatusCode.OK));
        using var other=NewClient();await Login(other,"manager2");Assert.That((await other.GetAsync($"/Orders/Details/{id}")).StatusCode,Is.EqualTo(HttpStatusCode.NotFound));
        fields=await Token(client,$"/Orders/Edit/{id}",new(){{"SupplierId","2"},{"ExpectedDate",DateTime.Today.AddDays(8).ToString("yyyy-MM-dd")},{"Notes","updated"},{"Lines[0].ProductId","1"},{"Lines[0].Quantity","5"}});
        var edited=await client.PostAsync($"/Orders/Edit/{id}",new FormUrlEncodedContent(fields));
        Assert.That(edited.StatusCode,Is.EqualTo(HttpStatusCode.Redirect),WebUtility.HtmlDecode(await edited.Content.ReadAsStringAsync()));
        Assert.That(orders.GetById(id)!.SupplierId,Is.EqualTo(1));Assert.That(items.GetByOrderId(id).Single().QuantityOrdered,Is.EqualTo(5));
        fields=await Token(client,$"/Orders/Delete/{id}");var deleted=await client.PostAsync($"/Orders/Delete/{id}",new FormUrlEncodedContent(fields));
        Assert.That(deleted.StatusCode,Is.EqualTo(HttpStatusCode.Redirect));Assert.That(orders.GetById(id),Is.Null);Assert.That(items.GetByOrderId(id),Is.Empty);
    }
    [Test]public async Task InvalidNumericQuantity_RendersSameFormAndDoesNotPersist()
    {
        await Login(client);var orders=new SupplyOrderRepository(ConnectionFactory);var count=orders.GetAll().Count;
        var fields=await Token(client,"/Orders/Create",new(){{"SupplierId","1"},{"ExpectedDate",DateTime.Today.AddDays(7).ToString("yyyy-MM-dd")},{"Lines[0].ProductId","1"},{"Lines[0].Quantity","not-a-number"}});
        var response=await client.PostAsync("/Orders/Create",new FormUrlEncodedContent(fields));
        Assert.That(response.StatusCode,Is.EqualTo(HttpStatusCode.OK));Assert.That(orders.GetAll().Count,Is.EqualTo(count));
        Assert.That(await response.Content.ReadAsStringAsync(),Does.Contain("not-a-number"));
    }
    [Test]public async Task StatusChange_IsSeparateAndDeliveredOrderCannotBeEdited()
    {
        await Login(client);var order=new SupplyOrderRepository(ConnectionFactory).GetById(1)!;
        var fields=await Token(client,"/Orders/ChangeStatus/1",new(){{"Status","Ordered"}});
        Assert.That((await client.PostAsync("/Orders/ChangeStatus/1",new FormUrlEncodedContent(fields))).StatusCode,Is.EqualTo(HttpStatusCode.Redirect));
        var stored=new SupplyOrderRepository(ConnectionFactory).GetById(1)!;Assert.That(stored.Status,Is.EqualTo("Ordered"));Assert.That(stored.Notes,Is.EqualTo(order.Notes));
        fields=await Token(client,"/Orders/ChangeStatus/1",new(){{"Status","Delivered"}});
        await client.PostAsync("/Orders/ChangeStatus/1",new FormUrlEncodedContent(fields));
        Assert.That((await client.GetAsync("/Orders/Edit/1")).StatusCode,Is.EqualTo(HttpStatusCode.Redirect));
    }
    [Test]public async Task PasswordChange_UpdatesWpfCredentialsAndInvalidatesExistingCookies()
    {
        await Login(client);using var oldSession=NewClient();await Login(oldSession);
        var fields=await Token(client,"/Account/ChangePassword",new(){{"CurrentPassword","Manager123!"},{"NewPassword","Changed123!"},{"ConfirmPassword","Changed123!"}});
        var response=await client.PostAsync("/Account/ChangePassword",new FormUrlEncodedContent(fields));Assert.That(response.StatusCode,Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That((await oldSession.GetAsync("/Orders")).Headers.Location!.OriginalString,Does.Contain("/Account/Login"));
        Assert.That(PasswordHasher.Verify("Changed123!",new WarehouseManagerRepository(ConnectionFactory).GetById(1)!.PasswordHash),Is.True);
        Assert.That((await Login(client,"manager1","Changed123!")).StatusCode,Is.EqualTo(HttpStatusCode.Redirect));
    }
    [Test]public async Task Localization_ChangesViaCookie_AndUnknownPageIsFriendly404()
    {
        var html=WebUtility.HtmlDecode(await client.GetStringAsync("/?culture=en-US"));Assert.That(html,Does.Contain("Warehouse and supply management"));
        var fields=await Token(client,"/",new(){{"culture","en-US"},{"returnUrl","https://evil.example"}});
        var response=await client.PostAsync("/Home/SetLanguage",new FormUrlEncodedContent(fields));Assert.That(response.Headers.Location!.OriginalString,Does.Not.Contain("evil"));
        html=await client.GetStringAsync("/");Assert.That(html,Does.Contain("Warehouse and supply management"));
        var missing=await client.GetAsync("/does-not-exist");Assert.That(missing.StatusCode,Is.EqualTo(HttpStatusCode.NotFound));Assert.That(await missing.Content.ReadAsStringAsync(),Does.Contain("Page not found"));
        await Login(client);
        fields=await Token(client,"/Account/Profile");
        Assert.That((await client.PostAsync("/Account/Logout",new FormUrlEncodedContent(fields))).StatusCode,Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(await client.GetStringAsync("/"),Does.Contain("You have signed out."));
        Assert.That(await client.GetStringAsync("/"),Does.Not.Contain("You have signed out."));
    }
    [Test]public async Task UnexpectedException_ReturnsSafeErrorPageWithRequestId()
    {
        using var broken=factory.WithWebHostBuilder(b=>b.ConfigureServices(s=>{s.RemoveAll<ICatalogService>();s.AddSingleton<ICatalogService,BrokenCatalog>();}));
        using var http=broken.CreateClient(new(){AllowAutoRedirect=false,BaseAddress=new Uri("https://localhost")});
        var response=await http.GetAsync("/Catalog");var html=await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode,Is.EqualTo(HttpStatusCode.InternalServerError));Assert.That(html,Does.Not.Contain("SECRET_CONNECTION_STRING"));Assert.That(html,Does.Not.Contain("StackTrace"));
    }
    private sealed class BrokenCatalog:ICatalogService
    {
        public IReadOnlyList<Product> Search(string? search)=>throw new InvalidOperationException("SECRET_CONNECTION_STRING");
        public Product? GetById(int id)=>null;
    }
}
