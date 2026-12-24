namespace Osrs.Web.Features.Sync;

public sealed record HiscoreResult(IReadOnlyList<HiscoreSkill> Skills, IReadOnlyList<HiscoreActivity> Activities);
public sealed record HiscoreSkill(string Name, int Rank, int Level, long Xp);
public sealed record HiscoreActivity(string Name, int Rank, int Score);

public interface IHiscoresClient
{
    Task<HiscoreResult> GetAsync(string playerName, CancellationToken cancel);
}

/// <summary>Jagex's public hiscores. No key or login.</summary>
public sealed class HiscoresClient(HttpClient http, TimeProvider clock) : IHiscoresClient
{
    public const string BaseAddress = "https://secure.runescape.com/";

    public async Task<HiscoreResult> GetAsync(string playerName, CancellationToken cancel)
    {
        var result = await ExternalApi.GetAsync<HiscoreResult>(
            http, $"m=hiscore_oldschool/index_lite.json?player={Uri.EscapeDataString(playerName)}",
            "The hiscores", clock.GetUtcNow(), cancel,
            notFound: $"The hiscores don't know a player called \"{playerName}\".");

        if (result.Skills is not { Count: > 0 } || result.Activities is null)
            throw new ExternalApiException("The hiscores sent an answer in an unexpected format.");
        return result;
    }
}
