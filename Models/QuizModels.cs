namespace AiAssistantApi.Models;

public record QuizQuestionDto(string Question, List<string> Options, int CorrectIndex);
public record GenerateQuizRequest(string Text, string Topic, int Count = 7);
public record SaveQuizResultRequest(string Topic, int Score, int TotalQuestions);
public record QuizResultDto(int Id, string Topic, int Score, int TotalQuestions, int Percentage, DateTime CreatedAt);
