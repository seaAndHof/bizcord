using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using MessageClient;
using MessagingService.Api;
using MessagingService.Application;
using MessagingService.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Shared.Contracts.Saga;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddJsonConsole(); // one line per log entry, easier to ship

// In docker-compose the signing key comes from Vault. Tests set Jwt:SigningKey instead.
if (builder.Configuration["VAULT_ADDR"] is { } vaultAddress)
{
    using var vault = new HttpClient { BaseAddress = new Uri(vaultAddress) };
    vault.DefaultRequestHeaders.Add("X-Vault-Token", builder.Configuration["VAULT_TOKEN"]);
    var secret = await vault.GetFromJsonAsync<JsonElement>("v1/secret/data/messaging");
    builder.Configuration["Jwt:SigningKey"] =
        secret.GetProperty("data").GetProperty("data").GetProperty("JwtSigningKey").GetString();
}

var signingKey = builder.Configuration["Jwt:SigningKey"]
    ?? throw new InvalidOperationException("Jwt:SigningKey is missing.");

// The service checks tokens itself, so calling it directly doesn't get around the gateway.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
        RoleClaimType = "role"
    };
});

builder.Services.AddControllers();
builder.Services.AddGraphQLServer().AddQueryType<MessageQueries>();
builder.Services.AddMessageClient($"host={builder.Configuration["RABBITMQ_HOST"] ?? "localhost"}");
builder.Services.AddSingleton<IMessageRepository, InMemoryMessageRepository>();
builder.Services.AddSingleton<MessageService>();
builder.Services.AddSingleton<AttachmentSaga>();

var app = builder.Build();

// The quota service's replies drive the attachment saga.
var bus = app.Services.GetRequiredService<IMessageClient>();
var saga = app.Services.GetRequiredService<AttachmentSaga>();
await bus.SubscribeAsync<QuotaReserved>("messaging", saga.Handle);
await bus.SubscribeAsync<QuotaRejected>("messaging", saga.Handle);

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGraphQL();

app.Run();
