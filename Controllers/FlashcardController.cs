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
public class FlashcardController(AppDbContext db, FlashcardService flashcardService) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var cards = await db.Flashcards
            .Where(f => f.UserId == UserId)
            .OrderBy(f => f.NextReviewDate)
            .Select(f => new FlashcardDto(f.Id, f.Question, f.Answer, f.Topic, f.NextReviewDate, f.RepetitionCount, f.EaseFactor))
            .ToListAsync();
        return Ok(cards);
    }

    [HttpGet("due")]
    public async Task<IActionResult> GetDue()
    {
        var cards = await db.Flashcards
            .Where(f => f.UserId == UserId && f.NextReviewDate <= DateTime.UtcNow)
            .Select(f => new FlashcardDto(f.Id, f.Question, f.Answer, f.Topic, f.NextReviewDate, f.RepetitionCount, f.EaseFactor))
            .ToListAsync();
        return Ok(cards);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateFlashcardRequest req)
    {
        var card = new Flashcard { UserId = UserId, Question = req.Question, Answer = req.Answer, Topic = req.Topic };
        db.Flashcards.Add(card);
        await db.SaveChangesAsync();
        return Ok(new FlashcardDto(card.Id, card.Question, card.Answer, card.Topic, card.NextReviewDate, 0, 2.5));
    }

    [HttpPost("generate")]
    public async Task<IActionResult> Generate([FromBody] GenerateFlashcardsRequest req)
    {
        var normalizedTopic = Uri.UnescapeDataString(req.Topic).Trim();

        var existing = await db.Flashcards
            .Where(f => f.UserId == UserId && f.Topic == normalizedTopic)
            .Select(f => new FlashcardDto(f.Id, f.Question, f.Answer, f.Topic, f.NextReviewDate, f.RepetitionCount, f.EaseFactor))
            .ToListAsync();

        if (existing.Count > 0)
            return Ok(existing);

        var generated = await flashcardService.GenerateFromText(req.Text, req.Topic, req.Count);
        var cards = generated.Select(g => new Flashcard
        {
            UserId = UserId, Question = g.Question, Answer = g.Answer, Topic = normalizedTopic
        }).ToList();

        db.Flashcards.AddRange(cards);

        var pdfRecord = await db.PdfSummaries
            .FirstOrDefaultAsync(p => p.UserId == UserId && p.Topic == normalizedTopic);
        if (pdfRecord is not null)
            pdfRecord.FlashcardsGenerated = true;

        await db.SaveChangesAsync();

        return Ok(cards.Select(c => new FlashcardDto(c.Id, c.Question, c.Answer, c.Topic, c.NextReviewDate, 0, 2.5)));
    }

    [HttpPost("{id}/review")]
    public async Task<IActionResult> Review(int id, [FromBody] ReviewRequest req)
    {
        var card = await db.Flashcards.FirstOrDefaultAsync(f => f.Id == id && f.UserId == UserId);
        if (card is null) return NotFound();

        var (ef, interval, reps, nextReview) = FlashcardService.ApplySm2(card, req.Quality);
        card.EaseFactor = ef;
        card.Interval = interval;
        card.RepetitionCount = reps;
        card.NextReviewDate = nextReview;

        await db.SaveChangesAsync();
        return Ok(new { nextReviewDate = nextReview, interval });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var card = await db.Flashcards.FirstOrDefaultAsync(f => f.Id == id && f.UserId == UserId);
        if (card is null) return NotFound();
        db.Flashcards.Remove(card);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
