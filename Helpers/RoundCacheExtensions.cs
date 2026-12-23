using ITransitionTask4.Models;
using Microsoft.Extensions.Caching.Memory;

namespace ITransitionTask4.Helpers;

public static class RoundCacheExtensions
{
    private static readonly TimeSpan RoundLifetime = TimeSpan.FromMinutes(15);

    public static void SaveRound(this IMemoryCache cache, RoundData round)
    {
        cache.Set($"round:{round.Id}", round, new MemoryCacheEntryOptions
        {
            Size = 1,
            AbsoluteExpirationRelativeToNow = RoundLifetime
        });
    }

    public static RoundData? TakeRound(this IMemoryCache cache, string? roundId)
    {
        if (string.IsNullOrWhiteSpace(roundId))
            return null;

        var key = $"round:{roundId}";
        if (!cache.TryGetValue(key, out RoundData? round))
            return null;

        cache.Remove(key);
        return round;
    }
}
