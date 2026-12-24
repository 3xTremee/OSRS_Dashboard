namespace Osrs.Web.Features.Sync;

public sealed record LatestPrices(Dictionary<string, LatestPrice> Data);
public sealed record LatestPrice(long? High, long? Low);

public interface IPricesClient
{
    Task<IReadOnlyDictionary<int, LatestPrice>> GetAsync(IReadOnlySet<int> itemIds, CancellationToken cancel);
}

/// <summary>The OSRS Wiki's public real-time prices. One request returns every item, as the Wiki asks clients to do.</summary>
public sealed class PricesClient(HttpClient http, TimeProvider clock) : IPricesClient
{
    public const string BaseAddress = "https://prices.runescape.wiki/";

    public async Task<IReadOnlyDictionary<int, LatestPrice>> GetAsync(IReadOnlySet<int> itemIds, CancellationToken cancel)
    {
        var latest = await ExternalApi.GetAsync<LatestPrices>(
            http, "api/v1/osrs/latest", "The Wiki's price service", clock.GetUtcNow(), cancel);
        if (latest.Data is null)
            throw new ExternalApiException("The Wiki's price service sent an answer in an unexpected format.");

        return itemIds
            .Where(id => latest.Data.ContainsKey(id.ToString()))
            .ToDictionary(id => id, id => latest.Data[id.ToString()]);
    }
}
