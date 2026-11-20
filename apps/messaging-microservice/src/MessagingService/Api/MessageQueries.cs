using MessagingService.Application;
using Shared.Contracts.Models;

namespace MessagingService.Api;

// Read-only GraphQL view over the same MessageService as the REST API.
public class MessageQueries
{
    public IEnumerable<MessageDto> GetMessages(Guid channelId, [Service] MessageService messages) =>
        messages.List(channelId).Select(MessagesController.ToDto);
}
