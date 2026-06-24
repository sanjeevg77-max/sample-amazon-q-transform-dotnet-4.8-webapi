using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ProductsWebAPI.Service;
using SimpleInjector;
using SimpleInjector.Integration.AspNetCore.Mvc;
using SimpleInjector.Lifestyles;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// SimpleInjector container setup
// Replaces: DependencyInjectionSetup.Configure() (previously used
//           SimpleInjector.Integration.WebApi + SimpleInjectorWebApiDependencyResolver)
// ---------------------------------------------------------------------------
var container = new Container();
container.Options.DefaultScopedLifestyle = new AsyncScopedLifestyle();

// Register MVC/Web API controllers
// Replaces: GlobalConfiguration.Configure(WebApiConfig.Register)
// Attribute routing on controllers replaces config.MapHttpAttributeRoutes()
builder.Services.AddControllers();

// Bridge SimpleInjector with ASP.NET Core's IServiceCollection.
// AddSimpleInjector enables cross-wiring so that ASP.NET Core built-in
// services (ILogger, IConfiguration, etc.) are resolvable from SimpleInjector.
builder.Services.AddSimpleInjector(container, options =>
{
    // AddAspNetCore() enables SimpleInjector to resolve controllers,
    // middleware, and other ASP.NET Core integration points.
    options.AddAspNetCore()
           .AddControllerActivation(); // replaces RegisterWebApiControllers()
});

// ---------------------------------------------------------------------------
// Application-level registrations in SimpleInjector
// Migrated from: container.Register<IProductsService, ProductsService>(Lifestyle.Scoped)
// ---------------------------------------------------------------------------
container.Register<IProductsService, ProductsService>(Lifestyle.Scoped);

// ---------------------------------------------------------------------------
// Build the application
// ---------------------------------------------------------------------------
var app = builder.Build();

// Finalises the SimpleInjector/ASP.NET Core bridge and calls container.Verify().
// Replaces the explicit container.Verify() call in DependencyInjectionSetup.Configure().
((IApplicationBuilder)app).UseSimpleInjector(container);

// ---------------------------------------------------------------------------
// Middleware pipeline  (migrated from Startup.Configure())
// ---------------------------------------------------------------------------

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

// Replaces config.MapHttpAttributeRoutes().
// Attribute routes ([Route("api/products")], [HttpGet], etc.) defined on
// ProductsController are discovered automatically.
// The legacy default HttpRoute ("api/{controller}/{id}") is intentionally
// removed — all endpoints are covered by explicit attribute routes.
app.MapControllers();

container.Verify();

app.Run();
