using System.Collections.Concurrent;
using MessageClient;
using Shared.Contracts.Saga;

const long limitBytes = 10 * 1024 * 1024; // per user

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddMessageClient($"host={builder.Configuration["RABBITMQ_HOST"] ?? "localhost"}");

var app = builder.Build();
var bus = app.Services.GetRequiredService<IMessageClient>();
var reservations = new ConcurrentDictionary<Guid, ReserveQuota>(); // by saga id, in memory

await bus.SubscribeAsync<ReserveQuota>("quota", (request, token) =>
{
    var used = reservations.Values.Where(r => r.UserId == request.UserId).Sum(r => r.SizeBytes);
    if (used + request.SizeBytes > limitBytes)
        return bus.PublishAsync(new QuotaRejected(request.SagaId), token);

    reservations[request.SagaId] = request;
    return bus.PublishAsync(new QuotaReserved(request.SagaId), token);
});

await bus.SubscribeAsync<ReleaseQuota>("quota", (request, _) =>
{
    reservations.TryRemove(request.SagaId, out var _);
    return Task.CompletedTask;
});

app.Run();
