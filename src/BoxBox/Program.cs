using System.Text.Json;
using System.Text.Json.Serialization;
using BoxBox.Browser;
using BoxBox.Feed;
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
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<LiveFeed>();
builder.Services.AddHostedService(services => services.GetRequiredService<LiveFeed>());
builder.Services.AddSignalR()
    .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

builder.Services.AddHealthChecks().AddCheck<TelemetryHealthCheck>("telemetry");

if (!builder.Environment.IsDevelopment())
{
    builder.Services.AddSingleton<IBrowserLauncher, ShellBrowserLauncher>();
    builder.Services.AddHostedService<BrowserLaunchService>();
}

WebApplication app = builder.Build();

app.UseStaticFiles();

app.UseWhen(context => context.Request.Path.StartsWithSegments(LiveHub.Path), live => live.Use(OriginCheck.RefuseOtherSitesAsync));

app.MapHealthChecks("/health", new() { ResponseWriter = HealthResponseWriter.WriteAsync });

app.MapHub<LiveHub>(LiveHub.Path, options => options.TransportMaxBufferSize = LiveHub.SendBufferBytes);

app.Map("/api/{**path}", () => Results.NotFound());

app.MapFallbackToFile("index.html");

app.Run();
