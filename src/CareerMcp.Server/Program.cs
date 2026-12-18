using System.Security.Cryptography;
using System.Text;
using CareerMcp.Server;
using ModelContextProtocol.Server;

var builder = WebApplication.CreateBuilder(args);
var options = builder.Configuration.GetSection("Career").Get<CareerOptions>() ?? new();
var token = options.AccessToken;
if (string.IsNullOrWhiteSpace(token) || token.Length < 32)
    throw new InvalidOperationException("Set Career__AccessToken to a secret of at least 32 characters.");

builder.Services.AddSingleton(options);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpClient("profile", client => client.Timeout = TimeSpan.FromSeconds(15))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddSingleton<ProfileProvider>();
builder.Services.AddMcpServer().WithHttpTransport().WithTools<CareerTools>();

var app = builder.Build();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/mcp"))
    {
        if (context.Request.Headers.ContainsKey("Origin"))
        {
            context.Response.StatusCode = 403;
            return;
        }
        var actual = context.Request.Headers.Authorization.ToString();
        if (!CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(actual), Encoding.UTF8.GetBytes("Bearer " + token)))
        {
            context.Response.StatusCode = 401;
            context.Response.Headers.WWWAuthenticate = "Bearer";
            return;
        }
    }
    await next();
});
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapMcp("/mcp");
app.Run();
