using MessageClient;
using MessagingService.Domain;
using MessagingService.Infrastructure;
using Shared.Contracts.Events;

namespace MessagingService.Application;

public class MessageService(IMessageRepository repository, IMessageClient messageClient)
{
    public async Task<Message> PostAsync(Guid channelId, Guid authorId, string content)
    {
        var message = Message.Create(channelId, authorId, content);
        repository.Save(message);

        await PublishPostedAsync(message);

        return message;
    }

    public Task PublishPostedAsync(Message message, CancellationToken cancellationToken = default) =>
        messageClient.PublishAsync(new MessagePostedEvent
        {
            MessageId = message.Id,
            ChannelId = message.ChannelId,
            AuthorId = message.AuthorId,
            Content = message.Content.Value,
            PostedAt = message.PostedAt
        }, cancellationToken);

    public Message? Get(Guid id) => repository.Get(id) is { IsPending: false } message ? message : null;

    public IReadOnlyList<Message> List(Guid? channelId) =>
        repository.List(channelId).Where(m => !m.IsPending).ToList();

    public Message? Edit(Guid id, string content)
    {
        var message = Get(id);
        if (message is null)
            return null;

        message.Edit(content);
        repository.Save(message);
        return message;
    }

    public bool Delete(Guid id) => Get(id) is not null && repository.Delete(id);
}
