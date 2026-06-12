using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/config.js", (IConfiguration configuration) =>
{
    var apiBaseUrl = configuration["Api:BaseUrl"] ?? "http://localhost:5101";
    var body = $"window.__FIRMEZA_CONFIG__ = Object.freeze({{ apiBaseUrl: {JsonSerializer.Serialize(apiBaseUrl)} }});";
    return Results.Text(body, "application/javascript");
});

app.MapGet("/health", () => Results.Ok(new
{
    service = "Firmeza.Frontend",
    status = "ok"
}));

app.MapFallbackToFile("index.html");

app.Run();
