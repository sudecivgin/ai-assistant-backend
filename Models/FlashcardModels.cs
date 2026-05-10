namespace AiAssistantApi.Models;

public record FlashcardDto(int Id, string Question, string Answer, string Topic, DateTime NextReviewDate, int RepetitionCount, double EaseFactor);
public record CreateFlashcardRequest(string Question, string Answer, string Topic);
public record GenerateFlashcardsRequest(string Text, string Topic, int Count = 10);
public record ReviewRequest(int Quality);
