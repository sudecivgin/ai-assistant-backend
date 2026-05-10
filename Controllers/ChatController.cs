using System.Security.Claims;
using AiAssistantApi.Data;
using AiAssistantApi.Models;
using AiAssistantApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AiAssistantApi.Controllers;

[ApiController]
[Route("api/chat")]
[Authorize]
public class ChatController(AppDbContext db, OllamaService ollama, ILogger<ChatController> logger) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    [HttpGet("conversations")]
    public async Task<IActionResult> GetConversations()
    {
        var conversations = await db.ChatConversations
            .Where(c => c.UserId == UserId)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new ConversationDto(
                c.Id,
                c.Title,
                db.ChatEntries
                    .Where(e => e.ConversationId == c.Id)
                    .OrderByDescending(e => e.CreatedAt)
                    .Select(e => e.Text)
                    .FirstOrDefault(),
                c.CreatedAt
            ))
            .ToListAsync();

        return Ok(conversations);
    }

    [HttpPost("conversations")]
    public async Task<IActionResult> CreateConversation()
    {
        var conversation = new ChatConversation { UserId = UserId };
        db.ChatConversations.Add(conversation);
        await db.SaveChangesAsync();
        return Ok(new ConversationDto(conversation.Id, conversation.Title, null, conversation.CreatedAt));
    }

    [HttpDelete("conversations/{id}")]
    public async Task<IActionResult> DeleteConversation(int id)
    {
        var conversation = await db.ChatConversations
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == UserId);
        if (conversation is null) return NotFound();
        db.ChatConversations.Remove(conversation);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("conversations/{id}/messages")]
    public async Task<IActionResult> GetMessages(int id)
    {
        var exists = await db.ChatConversations
            .AnyAsync(c => c.Id == id && c.UserId == UserId);
        if (!exists) return NotFound();

        var messages = await db.ChatEntries
            .Where(e => e.ConversationId == id)
            .OrderBy(e => e.CreatedAt)
            .Select(e => new ChatEntryDto(e.Id, e.Role, e.Text, e.CreatedAt))
            .ToListAsync();

        return Ok(messages);
    }

    [HttpPost("conversations/{id}/send")]
    public async Task<IActionResult> SendMessage(int id, [FromBody] SendMessageRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Message))
            return BadRequest("Mesaj boş olamaz.");

        var conversation = await db.ChatConversations
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == UserId);
        if (conversation is null) return NotFound();

        if (conversation.Title == "Yeni Sohbet" && conversation.Messages.Count == 0)
        {
            conversation.Title = req.Message.Length > 50
                ? req.Message[..50] + "..."
                : req.Message;
        }

        var userEntry = new ChatEntry
        {
            ConversationId = id,
            Role = "user",
            Text = req.Message,
        };
        db.ChatEntries.Add(userEntry);
        await db.SaveChangesAsync();

        var history = conversation.Messages
            .OrderBy(e => e.CreatedAt)
            .Select(e => new ChatMessage(e.Role, e.Text))
            .ToList();

        try
        {
            var reply = await ollama.SendMessageAsync(history, req.Message);

            var aiEntry = new ChatEntry
            {
                ConversationId = id,
                Role = "model",
                Text = reply,
            };
            db.ChatEntries.Add(aiEntry);
            await db.SaveChangesAsync();

            return Ok(new SendMessageResponse(reply, aiEntry.Id));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Ollama chat error");
            return StatusCode(500, new { error = ex.Message });
        }
    }
}
