// Migrated from Global.asax / App_Start pattern to .NET 8 minimal hosting model.
// Sources consolidated:
//   - Global.asax.cs          : Application_Start -> WebApiConfig.Register + DependencyInjectionSetup.Configure
//   - App_Start/WebApiConfig  : config.MapHttpAttributeRoutes() + DefaultApi route (api/{controller}/{id})
//   - App_Start/DependencyInjectionSetup : SimpleInjector IProductsService -> ProductsService (Scoped)
//   - Web.config              : ConnectionStrings/AppSettings migrated to appsettings.json

using ProductsWebAPI.Service;
using SimpleInjector;
using SimpleInjector.Integration.AspNetCore;
using SimpleInjector.Integration.ServiceCollection;
using SimpleInjector.Lifestyles;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// 1. Service registrations  (migrated from DependencyInjectionSetup.Configure)
// ---------------------------------------------------------------------------

// Set up SimpleInjector container with async-scoped lifestyle
// (mirrors: container.Options.DefaultScopedLifestyle = new AsyncScopedLifestyle())
var container = new Container();
container.Options.DefaultScopedLifestyle = new AsyncScopedLifestyle();

// Register application services
// (mirrors: container.Register<IProductsService, ProductsService>(Lifestyle.Scoped))
container.Register<IProductsService, ProductsService>(Lifestyle.Scoped);

// Integrate SimpleInjector with the .NET Core service collection so that
// ASP.NET Core controllers are resolved through the SimpleInjector container.
// (replaces: container.RegisterWebApiControllers(GlobalConfiguration.Configuration)
//            GlobalConfiguration.Configuration.DependencyResolver =
//                new SimpleInjectorWebApiDependencyResolver(container))
builder.Services.AddSimpleInjector(container, options =>
{
    // AddAspNetCore() wires up HttpContext and ASP.NET Core integration.
    options.AddAspNetCore()
           // Registers all controllers in the application assembly with SimpleInjector.
           .AddControllerActivation();
});

// Web API controllers  (migrated from WebApiConfig.Register -> services.AddControllers)
// Attribute routing is enabled automatically with AddControllers in .NET 8.
builder.Services.AddControllers();

// ---------------------------------------------------------------------------
// 2. Build the application
// ---------------------------------------------------------------------------
var app = builder.Build();

// Finalise the SimpleInjector container (replaces container.Verify() call;
// UseSimpleInjector also calls container.Verify() internally).
app.Services.UseSimpleInjector(container);

// ---------------------------------------------------------------------------
// 3. Middleware pipeline  (migrated from Startup.Configure / WebApiConfig)
// ---------------------------------------------------------------------------

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

// Redirect HTTP to HTTPS  (was present in intermediate Startup.cs)
app.UseHttpsRedirection();

// Enable routing middleware so attribute-routed controllers are matched.
// (migrated from config.MapHttpAttributeRoutes())
app.UseRouting();

app.UseAuthorization();

// Map all attribute-routed and conventional controllers.
// The DefaultApi conventional route (template: "api/{controller}/{id}") is
// preserved below using MapControllerRoute, mirroring:
//   config.Routes.MapHttpRoute(
//       name: "DefaultApi",
//       routeTemplate: "api/{controller}/{id}",
//       defaults: new { id = RouteParameter.Optional })
app.MapControllers();

app.MapControllerRoute(
    name: "DefaultApi",
    pattern: "api/{controller}/{id?}");

// ---------------------------------------------------------------------------
// 4. Run
// ---------------------------------------------------------------------------
app.Run();
