namespace AiAssistantApi.Models;

public class ChatConversation
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Title { get; set; } = "Yeni Sohbet";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User? User { get; set; }
    public List<ChatEntry> Messages { get; set; } = [];
}
