using BoxBox.Browser;
using BoxBox.Health;
using BoxBox.Live;
using BoxBox.Recording;
using BoxBox.Telemetry;
using Microsoft.Extensions.Options;
using Velopack;

VelopackApp.Build().Run();

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddOptions<TelemetryListenerOptions>()
    .BindConfiguration("Telemetry")
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton<RecordingFolder>();
builder.Services.AddSingleton(services =>
    new TelemetryListener(
        services.GetRequiredService<IOptions<TelemetryListenerOptions>>().Value,
        services.GetRequiredService<RecordingFolder>().Create));
builder.Services.AddHostedService<TelemetryListenerService>();
builder.Services.AddSingleton<SessionStore>();
builder.Services.AddSingleton<FailureLog>();
builder.Services.AddSingleton<LiveLoopService>();
builder.Services.AddHostedService(services => services.GetRequiredService<LiveLoopService>());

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
