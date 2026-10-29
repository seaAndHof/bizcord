using EasyNetQ;
using Polly;
using Polly.Timeout;

namespace MessageClient;

public class EasyNetQMessageClient(IBus bus) : IMessageClient
{
    // Each publish attempt gets 2 seconds, and a failed one is retried 3 times.
    private static readonly IAsyncPolicy PublishPolicy = Policy.WrapAsync(
        Policy.Handle<Exception>().WaitAndRetryAsync(3, attempt => TimeSpan.FromSeconds(attempt)),
        Policy.TimeoutAsync(2, TimeoutStrategy.Pessimistic));

    public Task PublishAsync<T>(T message, CancellationToken cancellationToken = default) where T : class =>
        PublishPolicy.ExecuteAsync(token => bus.PubSub.PublishAsync(message, token), cancellationToken);

    public Task SubscribeAsync<T>(string subscriptionId, Func<T, CancellationToken, Task> handler,
        CancellationToken cancellationToken = default) where T : class =>
        bus.PubSub.SubscribeAsync(subscriptionId, handler, _ => { }, cancellationToken);
}
