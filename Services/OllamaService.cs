using System.Text;
using System.Text.Json;
using AiAssistantApi.Models;

namespace AiAssistantApi.Services;

public class OllamaService(HttpClient http, IConfiguration config, ILogger<OllamaService> logger)
{
    private static readonly string SystemPrompt =
        "Sen bir AI çalışma asistanısın. Kullanıcıya ders konularını öğrenmesinde yardım ediyorsun. " +
        "Kısa, net ve anlaşılır cevaplar ver. Gerektiğinde örnekler kullan. Türkçe konuş.";

    public async Task<string> SendMessageAsync(List<ChatMessage> history, string newMessage)
    {
        var ollamaUrl = config["Ollama:BaseUrl"] ?? "http://localhost:11434";
        var model = config["Ollama:Model"] ?? "mistral";
        var url = $"{ollamaUrl}/api/chat";

        var messages = new List<object>
        {
            new { role = "system", content = SystemPrompt }
        };

        foreach (var msg in history)
            messages.Add(new { role = msg.Role == "model" ? "assistant" : "user", content = msg.Text });

        messages.Add(new { role = "user", content = newMessage });

        var body = JsonSerializer.Serialize(new { model, messages, stream = false });
        var response = await http.PostAsync(url, new StringContent(body, Encoding.UTF8, "application/json"));

        var responseBody = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            logger.LogError("Ollama error {Status}: {Body}", (int)response.StatusCode, responseBody);
            throw new HttpRequestException($"Ollama {(int)response.StatusCode}: {responseBody}");
        }

        using var doc = JsonDocument.Parse(responseBody);
        return doc.RootElement
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? "Cevap alınamadı.";
    }
}
