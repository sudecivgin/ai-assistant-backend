using System.Text.Json;
using AiAssistantApi.Models;

namespace AiAssistantApi.Services;

public class FlashcardService(OllamaService ai, RedisService redis)
{
    public async Task<List<FlashcardDto>> GenerateFromText(string text, string topic, int count)
    {
        var truncated = text[..Math.Min(text.Length, 3000)];
        var prompt = $"Aşağıdaki metinden {count} adet flashcard üret. Konu: {topic}\n\n" +
                     "SADECE şu JSON formatında yanıt ver, başka hiçbir şey yazma:\n" +
                     "[{\"question\": \"soru1\", \"answer\": \"cevap1\"}, {\"question\": \"soru2\", \"answer\": \"cevap2\"}]\n\n" +
                     $"Metin:\n{truncated}";

        var cached = await redis.GetCacheAsync(prompt);
        var raw = cached ?? await ai.SendMessageAsync([], prompt);
        if (cached is null) await redis.SetCacheAsync(prompt, raw, TimeSpan.FromHours(24));

        var start = raw.IndexOf('[');
        var end = raw.LastIndexOf(']');
        if (start == -1 || end == -1) return [];

        var json = raw[start..(end + 1)];
        var items = JsonSerializer.Deserialize<List<JsonElement>>(json);
        if (items is null) return [];

        return items.Select(item => new FlashcardDto(
            0,
            item.GetProperty("question").GetString() ?? "",
            item.GetProperty("answer").GetString() ?? "",
            topic,
            DateTime.UtcNow,
            0,
            2.5
        )).ToList();
    }

    public static (double easeFactor, int interval, int repetitions, DateTime nextReview)
        ApplySm2(Flashcard card, int quality)
    {
        var ef = card.EaseFactor;
        var interval = card.Interval;
        var reps = card.RepetitionCount;

        if (quality >= 3)
        {
            interval = reps == 0 ? 1 : reps == 1 ? 6 : (int)Math.Round(interval * ef);
            reps++;
            ef = Math.Max(1.3, ef + 0.1 - (5 - quality) * (0.08 + (5 - quality) * 0.02));
        }
        else
        {
            reps = 0;
            interval = 1;
        }

        return (ef, interval, reps, DateTime.UtcNow.AddDays(interval));
    }
}
