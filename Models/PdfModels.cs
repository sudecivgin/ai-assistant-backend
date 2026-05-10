namespace AiAssistantApi.Models;

public record PdfSummaryDto(int Id, string FileName, string Topic, string Summary, int CharacterCount, bool FlashcardsGenerated, DateTime CreatedAt);
