using BoxBox.Browser;
using BoxBox.Health;
using BoxBox.Live;
using BoxBox.Telemetry;
using Microsoft.Extensions.Options;
using Velopack;

VelopackApp.Build().Run();

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddOptions<TelemetryListenerOptions>()
    .BindConfiguration("Telemetry")
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton(services =>
    new TelemetryListener(services.GetRequiredService<IOptions<TelemetryListenerOptions>>().Value));
builder.Services.AddHostedService<LiveLoopService>();

builder.Services.AddHealthChecks().AddCheck<TelemetryHealthCheck>("telemetry");

if (!builder.Environment.IsDevelopment())
{
    builder.Services.AddSingleton<IBrowserLauncher, ShellBrowserLauncher>();
    builder.Services.AddHostedService<BrowserLaunchService>();
}

WebApplication app = builder.Build();

app.UseStaticFiles();

app.MapHealthChecks("/health", new() { ResponseWriter = HealthResponseWriter.WriteAsync });

app.Map("/api/{**path}", () => Results.NotFound());

app.MapFallbackToFile("index.html");

app.Run();
