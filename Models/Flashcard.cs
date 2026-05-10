namespace AiAssistantApi.Models;

public class Flashcard
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public string Topic { get; set; } = string.Empty;

    public double EaseFactor { get; set; } = 2.5;
    public int Interval { get; set; } = 1;
    public int RepetitionCount { get; set; } = 0;
    public DateTime NextReviewDate { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User? User { get; set; }
}
