using System.Collections.Concurrent;
using MessageClient;
using MessagingService.Domain;
using MessagingService.Infrastructure;
using Shared.Contracts.Saga;

namespace MessagingService.Application;

// Runs the saga in docs/saga.md: save as pending, reserve quota, publish.
public class AttachmentSaga(MessageService messageService, IMessageRepository messages, IMessageClient bus,
    ILogger<AttachmentSaga> logger)
{
    // Saga state: the pending message of each running saga.
    private readonly ConcurrentDictionary<Guid, Guid> _pending = new();

    public async Task StartAsync(Guid channelId, Guid authorId, string content, long sizeBytes)
    {
        var message = Message.Create(channelId, authorId, content, isPending: true);
        messages.Save(message);
        var sagaId = Guid.NewGuid();
        _pending[sagaId] = message.Id;

        await bus.PublishAsync(new ReserveQuota(sagaId, authorId, sizeBytes));
    }

    public async Task Handle(QuotaReserved reply, CancellationToken cancellationToken)
    {
        if (!_pending.TryRemove(reply.SagaId, out var messageId))
            return;

        var message = messages.Get(messageId)!;
        message.Confirm();
        messages.Save(message);
        try
        {
            await messageService.PublishPostedAsync(message, cancellationToken);
        }
        catch (Exception e)
        {
            logger.LogWarning("Saga {SagaId}: publish failed ({Error}), undoing", reply.SagaId, e.Message);
            messages.Delete(messageId);
            await bus.PublishAsync(new ReleaseQuota(reply.SagaId), cancellationToken);
        }
    }

    public Task Handle(QuotaRejected reply, CancellationToken cancellationToken)
    {
        if (_pending.TryRemove(reply.SagaId, out var messageId))
        {
            logger.LogWarning("Saga {SagaId}: quota exceeded, deleting the message", reply.SagaId);
            messages.Delete(messageId);
        }
        return Task.CompletedTask;
    }
}
