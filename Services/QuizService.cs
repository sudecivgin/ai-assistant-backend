using System.Text.Json;
using AiAssistantApi.Models;

namespace AiAssistantApi.Services;

public class QuizService(OllamaService ai, RedisService redis)
{
    public async Task<List<QuizQuestionDto>> GenerateFromText(string text, string topic, int count)
    {
        var truncated = text[..Math.Min(text.Length, 2500)];
        var prompt =
            $"Sen bir sınav hazırlayıcısın. Aşağıdaki metinden {count} adet çoktan seçmeli Türkçe soru üret.\n\n" +
            "Yanıtın YALNIZCA aşağıdaki formatta geçerli bir JSON dizisi olsun, başka hiçbir açıklama veya markdown ekleme:\n" +
            "[\n" +
            "  {\n" +
            "    \"question\": \"Soru metni burada\",\n" +
            "    \"options\": [\"Birinci şık\", \"İkinci şık\", \"Üçüncü şık\", \"Dördüncü şık\"],\n" +
            "    \"correctIndex\": 0\n" +
            "  }\n" +
            "]\n\n" +
            "Kurallar:\n" +
            "- options dizisinde tam olarak 4 eleman olsun\n" +
            "- correctIndex 0,1,2 veya 3 olsun (doğru cevabın sıra numarası)\n" +
            "- Şıklara A) B) C) D) ekleme, sadece metin yaz\n" +
            "- JSON dışında HİÇBİR şey yazma\n\n" +
            $"Metin (Konu: {topic}):\n{truncated}";

        var cached = await redis.GetCacheAsync(prompt);
        var raw = cached ?? await ai.SendMessageAsync([], prompt);
        if (cached is null) await redis.SetCacheAsync(prompt, raw, TimeSpan.FromHours(24));

        raw = raw.Trim();
        if (raw.StartsWith("```")) raw = raw[raw.IndexOf('\n')..];
        if (raw.EndsWith("```")) raw = raw[..raw.LastIndexOf("```")];
        raw = raw.Trim();

        var start = raw.IndexOf('[');
        var end = raw.LastIndexOf(']');
        if (start == -1 || end == -1) return [];

        var json = raw[start..(end + 1)];

        List<JsonElement>? items;
        try { items = JsonSerializer.Deserialize<List<JsonElement>>(json); }
        catch { return []; }
        if (items is null) return [];

        var result = new List<QuizQuestionDto>();
        foreach (var item in items)
        {
            try
            {
                var question = item.GetProperty("question").GetString() ?? "";
                var options = item.GetProperty("options").EnumerateArray()
                    .Select(o => o.GetString() ?? "").ToList();
                var correctIndex = item.GetProperty("correctIndex").GetInt32();
                if (!string.IsNullOrWhiteSpace(question) && options.Count == 4 && correctIndex is >= 0 and <= 3)
                    result.Add(new QuizQuestionDto(question, options, correctIndex));
            }
            catch { }
        }
        return result;
    }
}
