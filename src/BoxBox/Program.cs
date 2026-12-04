WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();

WebApplication app = builder.Build();

app.UseStaticFiles();

app.MapHealthChecks("/health");

// Without this, an unknown API route would fall back to the web client's page with a 200.
app.Map("/api/{**path}", () => Results.NotFound());

app.MapFallbackToFile("index.html");

app.Run();
