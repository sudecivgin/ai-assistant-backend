using System.Security.Claims;
using AiAssistantApi.Data;
using AiAssistantApi.Models;
using AiAssistantApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AiAssistantApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class QuizController(QuizService quizService, AppDbContext db) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    [HttpPost("generate")]
    public async Task<IActionResult> Generate([FromBody] GenerateQuizRequest req)
    {
        var questions = await quizService.GenerateFromText(req.Text, req.Topic, req.Count);
        if (questions.Count == 0)
            return StatusCode(500, new { error = "Sorular üretilemedi, tekrar deneyin." });
        return Ok(questions);
    }

    [HttpPost("save")]
    public async Task<IActionResult> Save([FromBody] SaveQuizResultRequest req)
    {
        var percentage = req.TotalQuestions > 0
            ? (int)Math.Round((double)req.Score / req.TotalQuestions * 100)
            : 0;

        var result = new QuizResult
        {
            UserId = UserId,
            Topic = req.Topic,
            Score = req.Score,
            TotalQuestions = req.TotalQuestions,
            Percentage = percentage,
        };

        db.QuizResults.Add(result);
        await db.SaveChangesAsync();

        return Ok(new QuizResultDto(result.Id, result.Topic, result.Score, result.TotalQuestions, result.Percentage, result.CreatedAt));
    }

    [HttpGet("results")]
    public async Task<IActionResult> GetResults()
    {
        var results = await db.QuizResults
            .Where(q => q.UserId == UserId)
            .OrderByDescending(q => q.CreatedAt)
            .Select(q => new QuizResultDto(q.Id, q.Topic, q.Score, q.TotalQuestions, q.Percentage, q.CreatedAt))
            .ToListAsync();
        return Ok(results);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.QuizResults.FirstOrDefaultAsync(q => q.Id == id && q.UserId == UserId);
        if (item is null) return NotFound();
        db.QuizResults.Remove(item);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
