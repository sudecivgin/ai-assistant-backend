namespace AiAssistantApi.Models;

public class QuizResult
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Topic { get; set; } = string.Empty;
    public int Score { get; set; }
    public int TotalQuestions { get; set; }
    public int Percentage { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User? User { get; set; }
}
