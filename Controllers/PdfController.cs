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
public class PdfController(PdfService pdf, OllamaService ai, AppDbContext db, ILogger<PdfController> logger) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var summaries = await db.PdfSummaries
            .Where(p => p.UserId == UserId)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new PdfSummaryDto(p.Id, p.FileName, p.Topic, p.Summary, p.CharacterCount, p.FlashcardsGenerated, p.CreatedAt))
            .ToListAsync();
        return Ok(summaries);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.PdfSummaries.FirstOrDefaultAsync(p => p.Id == id && p.UserId == UserId);
        if (item is null) return NotFound();
        db.PdfSummaries.Remove(item);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("summarize")]
    public async Task<IActionResult> Summarize(IFormFile file)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { error = "PDF dosyası gerekli." });

        if (!file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "Sadece PDF dosyası yüklenebilir." });

        try
        {
            using var stream = file.OpenReadStream();
            var text = pdf.ExtractText(stream);

            if (string.IsNullOrWhiteSpace(text))
                return BadRequest(new { error = "PDF'ten metin çıkarılamadı." });

            var truncated = text.Length > 4000 ? text[..4000] : text;

            var prompt = $"Aşağıdaki PDF içeriğini Türkçe olarak özetle. " +
                         $"Ana konuları, önemli kavramları ve anahtar bilgileri madde madde listele:\n\n{truncated}";

            var summary = await ai.SendMessageAsync([], prompt);

            var decodedName = Uri.UnescapeDataString(file.FileName);
            var topic = Path.GetFileNameWithoutExtension(decodedName);
            var record = new PdfSummary
            {
                UserId = UserId,
                FileName = decodedName,
                Topic = topic,
                Summary = summary,
                CharacterCount = text.Length,
            };
            db.PdfSummaries.Add(record);
            await db.SaveChangesAsync();

            return Ok(new { id = record.Id, summary, characterCount = text.Length, topic });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "PDF summarize error");
            return StatusCode(500, new { error = ex.Message });
        }
    }
}
