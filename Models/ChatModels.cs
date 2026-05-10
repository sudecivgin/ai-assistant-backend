namespace AiAssistantApi.Models;

public record ChatMessage(string Role, string Text);

public record SendMessageRequest(string Message);

public record ConversationDto(int Id, string Title, string? LastMessage, DateTime CreatedAt);
public record ChatEntryDto(int Id, string Role, string Text, DateTime CreatedAt);
public record SendMessageResponse(string Reply, int MessageId);
