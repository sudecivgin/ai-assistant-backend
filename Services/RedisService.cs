using System.Security.Cryptography;
using System.Text;
using StackExchange.Redis;

namespace AiAssistantApi.Services;

public class RedisService(IConnectionMultiplexer redis)
{
    private readonly IDatabase _db = redis.GetDatabase();

    public async Task<string?> GetCacheAsync(string prompt)
    {
        var key = $"assistant:cache:{HashPrompt(prompt)}";
        var value = await _db.StringGetAsync(key);
        return value.HasValue ? value.ToString() : null;
    }

    public async Task SetCacheAsync(string prompt, string value, TimeSpan expiry)
    {
        var key = $"assistant:cache:{HashPrompt(prompt)}";
        await _db.StringSetAsync(key, value, expiry);
    }

    public async Task BlacklistTokenAsync(string token, DateTime expiry)
    {
        var ttl = expiry - DateTime.UtcNow;
        if (ttl <= TimeSpan.Zero) return;
        var key = $"assistant:blacklist:{HashPrompt(token)}";
        await _db.StringSetAsync(key, "1", ttl);
    }

    public async Task<bool> IsTokenBlacklistedAsync(string token)
    {
        var key = $"assistant:blacklist:{HashPrompt(token)}";
        return await _db.KeyExistsAsync(key);
    }

    private static string HashPrompt(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes);
    }
}
