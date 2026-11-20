using MessagingService.Application;
using MessagingService.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Contracts.Models;

namespace MessagingService.Api;

public record CreateMessageRequest(Guid ChannelId, Guid AuthorId, string Content, long AttachmentBytes = 0);

public record EditMessageRequest(string Content);

[ApiController]
[Route("api/messages")]
public class MessagesController(MessageService messages) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Post(CreateMessageRequest request,
        [FromHeader(Name = "X-UserId")] Guid? userId, // set by the gateway from the token
        [FromServices] AttachmentSaga saga)
    {
        var authorId = userId ?? request.AuthorId;
        try
        {
            if (request.AttachmentBytes > 0)
            {
                await saga.StartAsync(request.ChannelId, authorId, request.Content, request.AttachmentBytes);
                return Accepted(); // the message shows up once the quota is reserved
            }

            var message = await messages.PostAsync(request.ChannelId, authorId, request.Content);
            return CreatedAtAction(nameof(Get), new { id = message.Id }, ToDto(message));
        }
        catch (DomainException e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpGet("{id:guid}")]
    public IActionResult Get(Guid id) =>
        messages.Get(id) is { } message ? Ok(ToDto(message)) : NotFound();

    [HttpGet]
    public IEnumerable<MessageDto> List(Guid? channelId) =>
        messages.List(channelId).Select(ToDto);

    [HttpPut("{id:guid}")]
    public IActionResult Edit(Guid id, EditMessageRequest request)
    {
        try
        {
            return messages.Edit(id, request.Content) is { } message ? Ok(ToDto(message)) : NotFound();
        }
        catch (DomainException e)
        {
            return BadRequest(e.Message);
        }
    }

    [Authorize(Roles = "internal-service")]
    [HttpDelete("{id:guid}")]
    public IActionResult Delete(Guid id) =>
        messages.Delete(id) ? NoContent() : NotFound();

    internal static MessageDto ToDto(Message message) =>
        new(message.Id, message.ChannelId, message.AuthorId, message.Content.Value, message.PostedAt);
}
