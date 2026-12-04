using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using TradingCompany.BL;
using TradingCompany.DAL.Data;
using TradingCompany.DAL.Interfaces;
using TradingCompany.DAL.Repositories;
using TradingCompany.Mvc.Infrastructure;
using TradingCompany.Mvc.Localization;
using TradingCompany.Mvc.Mapping;
using TradingCompany.Mvc.Security;
var builder=WebApplication.CreateBuilder(args);
builder.Services.AddLocalization(o=>o.ResourcesPath="Resources");
builder.Services.AddControllersWithViews(o=>{
    o.Filters.Add<LogInvalidModelStateFilter>();
    o.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((value,field)=>"Некоректне значення поля / Invalid value: "+field);
}).AddViewLocalization().AddDataAnnotationsLocalization(o=>o.DataAnnotationLocalizerProvider=(_,factory)=>factory.Create(typeof(SharedResource)));
builder.Services.AddAutoMapper(cfg=>cfg.AddProfile<DtoToViewModelProfile>());
builder.Services.AddSingleton(TimeProvider.System);
var connection=Environment.GetEnvironmentVariable("TRADING_COMPANY_SQLSERVER")??builder.Configuration.GetConnectionString("TradingCompany")
    ??"Server=(localdb)\\MSSQLLocalDB;Initial Catalog=TradingCompanyDalDemo;Integrated Security=True;TrustServerCertificate=True;";
builder.Services.AddSingleton(new SqlServerConnectionFactory(connection));
builder.Services.AddScoped<DatabaseInitializer>();
builder.Services.AddScoped<IWarehouseManagerRepository,WarehouseManagerRepository>();
builder.Services.AddScoped<ISupplierRepository,SupplierRepository>();
builder.Services.AddScoped<IProductRepository,ProductRepository>();
builder.Services.AddScoped<IWarehouseStockRepository,WarehouseStockRepository>();
builder.Services.AddScoped<ISupplyOrderRepository,SupplyOrderRepository>();
builder.Services.AddScoped<ISupplyOrderItemRepository,SupplyOrderItemRepository>();
builder.Services.AddScoped<IOrderWorkflowRepository,OrderWorkflowRepository>();
builder.Services.AddScoped<IWebAccountRepository,WebAccountRepository>();
builder.Services.AddScoped<IWebAccountService,WebAccountService>();
builder.Services.AddScoped<ICatalogService,CatalogService>();
builder.Services.AddScoped<ManagerAccess>();
builder.Services.AddScoped<ISupplyOrderService,SupplyOrderService>();
builder.Services.AddScoped<IWarehouseService,WarehouseService>();
builder.Services.AddScoped<IOrderWorkflowService,OrderWorkflowService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CookieUserSession>();
builder.Services.AddScoped<ICurrentUser>(sp=>sp.GetRequiredService<CookieUserSession>());
builder.Services.AddScoped<IWebUserSession>(sp=>sp.GetRequiredService<CookieUserSession>());
builder.Services.AddScoped<AccountCookieEvents>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o=>{
    o.Cookie.Name="TradingCompany.Auth";o.Cookie.HttpOnly=true;o.Cookie.SameSite=SameSiteMode.Lax;o.Cookie.SecurePolicy=CookieSecurePolicy.SameAsRequest;
    o.LoginPath="/Account/Login";o.AccessDeniedPath="/Account/AccessDenied";o.ExpireTimeSpan=TimeSpan.FromMinutes(30);o.SlidingExpiration=true;o.EventsType=typeof(AccountCookieEvents);
});
builder.Services.AddAuthorization();
var app=builder.Build();
app.UseMiddleware<RequestTimingMiddleware>();
app.UseExceptionHandler("/Home/Error");
app.UseStatusCodePagesWithReExecute("/Home/StatusCode","?code={0}");
if(!app.Environment.IsDevelopment()) {app.UseHsts();app.UseHttpsRedirection();}
app.UseStaticFiles();
app.UseRequestLocalization(o=>{
    o.SetDefaultCulture(AppCultures.Ukrainian).AddSupportedCultures(AppCultures.Supported).AddSupportedUICultures(AppCultures.Supported);
    o.RequestCultureProviders=[new QueryStringRequestCultureProvider(),new CookieRequestCultureProvider()];
});
app.UseRouting();app.UseAuthentication();app.UseAuthorization();
app.MapControllerRoute("default","{controller=Home}/{action=Index}/{id?}");
if(builder.Configuration.GetValue("Database:InitializeOnStartup",true))await DatabaseBootstrapper.InitializeAsync(app.Services,app.Configuration);
app.Run();
public partial class Program { }
