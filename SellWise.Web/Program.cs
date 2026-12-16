using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Serilog;
using SellWise.Application;
using SellWise.Infrastructure;
using SellWise.Infrastructure.Persistence;
using SellWise.Web.Infrastructure;

// Bootstrap logger so failures before the host is built are still captured.
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Structured logging with Serilog. Sink choice is deliberate: console (stdout) so Docker /
    // systemd collect the logs; levels come from the "Serilog" section of configuration.
    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", "SellWise")
        .WriteTo.Console());

    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    // In Docker, keep the key ring on a volume so restarts don't log everyone out.
    var keysPath = builder.Configuration["DataProtection:KeysPath"];
    if (!string.IsNullOrEmpty(keysPath))
        builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keysPath));

    // Behind Caddy the app sees plain HTTP; trust X-Forwarded-* so it knows the real scheme.
    // The web container is only reachable through the proxy, so any forwarder is trusted.
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });

    builder.Services.AddSellWiseRateLimiting(builder.Configuration);
    builder.Services.AddSession();
    builder.Services.AddControllersWithViews();

    var app = builder.Build();

    // Demo data is on by default in Development. In production it must be enabled explicitly
    // (DemoData__Enabled=true) and given a password through configuration.
    var demoOptions = app.Configuration.GetSection("DemoData").Get<DemoDataOptions>() ?? new DemoDataOptions();
    if (app.Environment.IsDevelopment())
    {
        demoOptions.Enabled = app.Configuration.GetValue("DemoData:Enabled", true);
        demoOptions.AdminPassword ??= "Admin123!";
    }

    using (var scope = app.Services.CreateScope())
    {
        await DatabaseInitializer.InitializeAsync(scope.ServiceProvider, demoOptions);
    }

    if (args.Contains("--seed"))
    {
        Console.WriteLine("Database migrated and seeded.");
        return;
    }

    app.UseForwardedHeaders();

    if (app.Environment.IsDevelopment())
    {
        app.UseDeveloperExceptionPage();
    }
    else
    {
        app.UseExceptionHandler("/error");
        app.UseHsts();
    }

    app.UseSerilogRequestLogging();

    // Clickjacking / MIME-sniffing hardening. No Content-Security-Policy yet: the views use
    // inline scripts, so a meaningful policy needs nonces first (see README, Known limitations).
    app.Use(async (context, next) =>
    {
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["X-Frame-Options"] = "DENY";
        context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        await next(context);
    });

    app.UseRouting();
    app.UseSession();
    app.UseAuthentication();
    app.UseRateLimiter();   // after authentication, so limits can be per signed-in user
    app.UseAuthorization();

    app.MapStaticAssets();
    app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Dashboard}/{action=Index}/{id?}")
        .WithStaticAssets();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

// Lets the integration tests host the app with WebApplicationFactory<Program>.
public partial class Program;
