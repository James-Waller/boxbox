using BoxBox.Browser;
using Velopack;

VelopackApp.Build().Run();

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();

if (!builder.Environment.IsDevelopment())
{
    builder.Services.AddSingleton<IBrowserLauncher, ShellBrowserLauncher>();
    builder.Services.AddHostedService<BrowserLaunchService>();
}

WebApplication app = builder.Build();

app.UseStaticFiles();

app.MapHealthChecks("/health");

app.Map("/api/{**path}", () => Results.NotFound());

app.MapFallbackToFile("index.html");

app.Run();
