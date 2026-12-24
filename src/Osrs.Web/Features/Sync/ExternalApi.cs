using System.Net;
using Osrs.Core.Sync;

namespace Osrs.Web.Features.Sync;

/// <param name="blockFor">How long to stay away from the service, or null when a retry after the cooldown is fine.</param>
/// <param name="detail">What the server sent back, for the log. Never the address, because it holds the player name.</param>
public sealed class ExternalApiException(
    string message, TimeSpan? blockFor = null, Exception? inner = null, string? detail = null)
    : Exception(message, inner)
{
    public TimeSpan? BlockFor { get; } = blockFor;
    public string? Detail { get; } = detail;
}

/// <summary>
/// Shared rules for the public APIs we use: one plain GET, no login, no cookies, no redirects and no automatic retries.
/// A service that asks for a login or refuses us is left alone for a while.
/// </summary>
public static class ExternalApi
{
    /// <summary>Generic on purpose: it must not contain anything about the player.</summary>
    public const string UserAgent = "osrs-companion/1.0 (personal local app)";

    private static readonly TimeSpan RefusedBlock = TimeSpan.FromHours(24);

    public static IHttpClientBuilder AddExternalApi<TClient>(this IServiceCollection services, string baseAddress)
        where TClient : class =>
        services.AddHttpClient<TClient>(client =>
            {
                client.BaseAddress = new Uri(baseAddress);
                client.Timeout = TimeSpan.FromSeconds(20);
                client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                UseCookies = false,
                AllowAutoRedirect = false,
                AutomaticDecompression = DecompressionMethods.All
            });

    public static async Task<T> GetAsync<T>(
        HttpClient http, string path, string service, DateTimeOffset now, CancellationToken cancel, string? notFound = null)
    {
        string? detail = null;
        try
        {
            using var response = await http.GetAsync(path, cancel);
            detail = Describe(response);
            if (!response.IsSuccessStatusCode)
                throw Refusal(response, service, now, notFound);
            return await response.Content.ReadFromJsonAsync<T>(cancel)
                ?? throw new ExternalApiException($"{service} sent an empty answer.", detail: detail);
        }
        catch (OperationCanceledException e) when (!cancel.IsCancellationRequested)
        {
            throw new ExternalApiException($"{service} took too long to answer.", inner: e, detail: detail);
        }
        catch (HttpRequestException e)
        {
            throw new ExternalApiException($"Couldn't reach {service}.", inner: e, detail: detail);
        }
        catch (System.Text.Json.JsonException e)
        {
            throw new ExternalApiException($"{service} sent an answer in an unexpected format.", inner: e, detail: detail);
        }
    }

    private static ExternalApiException Refusal(
        HttpResponseMessage response, string service, DateTimeOffset now, string? notFound)
    {
        var status = response.StatusCode;
        var detail = Describe(response);
        if (status == HttpStatusCode.NotFound && notFound is not null)
            return new ExternalApiException(notFound, detail: detail);

        if (status is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable)
        {
            var retry = response.Headers.RetryAfter;
            var wait = retry?.Delta ?? retry?.Date - now ?? SyncPolicy.DefaultBlock;
            return new ExternalApiException(
                $"{service} asked us to slow down.", wait > TimeSpan.Zero ? wait : SyncPolicy.DefaultBlock, detail: detail);
        }

        if (status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden || (int)status is >= 300 and < 400)
            return new ExternalApiException($"{service} no longer allows access without a login, so it isn't used.", RefusedBlock, detail: detail);

        return new ExternalApiException($"{service} answered with error {(int)status}.", detail: detail);
    }

    private static string Describe(HttpResponseMessage response)
    {
        var server = response.Headers.Server.ToString();
        return $"status {(int)response.StatusCode}, server {(server.Length > 0 ? server : "unknown")}, "
            + $"content type {response.Content.Headers.ContentType?.MediaType ?? "none"}, "
            + $"retry after {response.Headers.RetryAfter?.ToString() ?? "not given"}";
    }
}
