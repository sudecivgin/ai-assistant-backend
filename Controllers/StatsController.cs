using System.Security.Claims;
using AiAssistantApi.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AiAssistantApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class StatsController(AppDbContext db) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var cards = await db.Flashcards
            .Where(f => f.UserId == UserId)
            .Select(f => new { f.EaseFactor, f.RepetitionCount, f.NextReviewDate })
            .ToListAsync();

        var now = DateTime.UtcNow;

        var totalCards = cards.Count;
        var dueCards = cards.Count(c => c.NextReviewDate <= now);
        var knownCards = cards.Count(c => c.RepetitionCount > 0 && c.EaseFactor >= 2.5);
        var totalPdfs = await db.PdfSummaries.CountAsync(p => p.UserId == UserId);
        var totalQuizzes = await db.QuizResults.CountAsync(q => q.UserId == UserId);
        var avgQuizScore = totalQuizzes > 0
            ? (int)Math.Round(await db.QuizResults.Where(q => q.UserId == UserId).AverageAsync(q => (double)q.Percentage))
            : 0;

        var dueTopics = await db.Flashcards
            .Where(f => f.UserId == UserId && f.NextReviewDate <= now)
            .GroupBy(f => f.Topic)
            .Select(g => new { topic = g.Key, count = g.Count() })
            .OrderByDescending(g => g.count)
            .Take(5)
            .ToListAsync();

        var lastQuiz = await db.QuizResults
            .Where(q => q.UserId == UserId)
            .OrderByDescending(q => q.CreatedAt)
            .Select(q => new { q.Topic, q.Score, q.TotalQuestions, q.Percentage, q.CreatedAt })
            .FirstOrDefaultAsync();

        return Ok(new
        {
            totalCards,
            dueCards,
            knownCards,
            totalPdfs,
            totalQuizzes,
            avgQuizScore,
            dueTopics,
            lastQuiz,
        });
    }
}
