using Application;
using Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Serilog;
using WebApi.BackgroundServices;
using WebApi.Extensions;
using WebApi.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog((services, logger) => logger
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.Services
    .AddValidatedOptions(builder.Configuration)
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddApi(builder.Configuration)
    .AddApiSecurity(builder.Configuration);
builder.Services.AddHostedService<OrderExpirationService>();

// Behind nginx (Docker) the client IP and scheme come from X-Forwarded-* headers. Enabled only via configuration,
// because trusting these headers on a directly exposed API would let clients spoof their IP (and bypass rate limiting).
var behindReverseProxy = builder.Configuration.GetValue<bool>("ReverseProxy:Enabled");
if (behindReverseProxy)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownIPNetworks.Clear(); // the proxy is on the private Docker network
        options.KnownProxies.Clear();
    });
}

var app = builder.Build();

await app.InitializeDatabaseAsync();

if (behindReverseProxy)
{
    app.UseForwardedHeaders();
}

// Request logging is the outermost middleware, so it logs the final status code set by the exception handler.
app.UseSerilogRequestLogging();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSecurityHeaders();

// Local single-container mode: the API also serves the React build from wwwroot (no nginx needed).
var serveFrontend = app.Configuration.GetValue<bool>("Frontend:Serve");
if (serveFrontend)
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
}

var swaggerEnabled = app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled");
if (swaggerEnabled)
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.DocumentTitle = "TripTix API");
}

// HTTPS + HSTS outside Development. Can be turned off when TLS is terminated by a proxy in front of the API.
if (!app.Environment.IsDevelopment() && app.Configuration.GetValue("Https:Enforce", true))
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseCors(CorsOptions.PolicyName);
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();
if (serveFrontend)
{
    // Every non-API route without a file extension is a React Router page (files like /assets/*.js are
    // served by the static files middleware); /api, /swagger and /health keep their own responses.
    app.MapFallbackToFile("{**path:nonfile:regex(^(?!api/|api$|swagger|health).*$)}", "index.html").AllowAnonymous();
}
else
{
    // The API has no home page: send people to the documentation instead of an empty 401.
    app.MapGet("/", () => swaggerEnabled
            ? Results.Redirect("/swagger")
            : Results.Ok(new { name = "TripTix API", health = "/health" }))
        .AllowAnonymous()
        .ExcludeFromDescription();
}
app.MapHealthChecks("/health", new HealthCheckOptions { ResponseWriter = HealthCheckResponseWriter.WriteAsync })
    .AllowAnonymous();

app.Run();

/// <summary>Entry point; public so integration tests can use WebApplicationFactory&lt;Program&gt;.</summary>
public partial class Program;
