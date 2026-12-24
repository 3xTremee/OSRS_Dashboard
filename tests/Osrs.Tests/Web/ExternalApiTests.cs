using System.Net;
using System.Net.Http.Headers;
using Osrs.Web.Features.Sync;

namespace Osrs.Tests.Web;

public class ExternalApiTests
{
    private sealed class FakeServer(Func<HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
        {
            Requests.Add(request);
            return Task.FromResult(respond());
        }
    }

    private static HttpResponseMessage Json(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, null, "application/json") };

    private static HiscoresClient Hiscores(FakeServer server) =>
        new(new HttpClient(server) { BaseAddress = new Uri(HiscoresClient.BaseAddress) }, TimeProvider.System);

    private static async Task<ExternalApiException> FailureAsync(Func<HttpResponseMessage> respond)
    {
        var server = new FakeServer(respond);
        var error = await Assert.ThrowsAsync<ExternalApiException>(() => Hiscores(server).GetAsync("Some Player", default));
        Assert.Single(server.Requests);
        return error;
    }

    [Fact]
    public async Task Reads_hiscores_with_one_request()
    {
        var server = new FakeServer(() => Json("""
            {"skills":[{"id":0,"name":"Overall","rank":5,"level":2161,"xp":248466028}],
             "activities":[{"id":1,"name":"Duke Sucellus","rank":-1,"score":95}]}
            """));
        var result = await Hiscores(server).GetAsync("Some Player", default);

        Assert.Equal(248_466_028, result.Skills.Single().Xp);
        Assert.Equal(95, result.Activities.Single().Score);
        var request = Assert.Single(server.Requests);
        Assert.Equal("https://secure.runescape.com/m=hiscore_oldschool/index_lite.json?player=Some%20Player", request.RequestUri!.AbsoluteUri);
        Assert.Null(request.Headers.Authorization);
    }

    [Fact]
    public async Task Prices_keep_only_the_tracked_items()
    {
        var server = new FakeServer(() => Json("""
            {"data":{"4151":{"high":1,"highTime":1,"low":1,"lowTime":1},"34719":{"high":9941630,"highTime":1,"low":null,"lowTime":null}}}
            """));
        var client = new PricesClient(new HttpClient(server) { BaseAddress = new Uri(PricesClient.BaseAddress) }, TimeProvider.System);
        var prices = await client.GetAsync(new HashSet<int> { 34719, 1 }, default);

        Assert.Equal([34719], prices.Keys);
        Assert.Equal(new LatestPrice(9_941_630, null), prices[34719]);
    }

    [Fact]
    public async Task Too_many_requests_respects_the_named_wait()
    {
        var error = await FailureAsync(() => new HttpResponseMessage(HttpStatusCode.TooManyRequests)
            { Headers = { RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromMinutes(7)) } });
        Assert.Equal(TimeSpan.FromMinutes(7), error.BlockFor);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, 1)]
    [InlineData(HttpStatusCode.ServiceUnavailable, 1)]
    [InlineData(HttpStatusCode.Unauthorized, 24)]
    [InlineData(HttpStatusCode.Forbidden, 24)]
    [InlineData(HttpStatusCode.Redirect, 24)]
    public async Task Refusals_keep_us_away(HttpStatusCode status, int hours) =>
        Assert.Equal(TimeSpan.FromHours(hours), (await FailureAsync(() => new HttpResponseMessage(status))).BlockFor);

    [Fact]
    public async Task A_server_error_says_what_came_back_but_not_who_was_asked_for()
    {
        var error = await FailureAsync(() => new HttpResponseMessage(HttpStatusCode.BadGateway)
        {
            Headers = { Server = { new ProductInfoHeaderValue("gateway", "1.0") } },
            Content = new StringContent("<html>", null, "text/html")
        });
        Assert.Equal("The hiscores answered with error 502.", error.Message);
        Assert.Null(error.BlockFor);
        Assert.Equal("status 502, server gateway/1.0, content type text/html, retry after not given", error.Detail);
    }

    [Fact]
    public async Task The_log_detail_covers_unreadable_and_missing_answers()
    {
        Assert.Contains("status 200", (await FailureAsync(() => Json("<html>"))).Detail);
        Assert.Null((await FailureAsync(() => throw new HttpRequestException("no network"))).Detail);
    }

    [Fact]
    public async Task Unknown_player_and_broken_answers_are_explained()
    {
        Assert.Contains("Some Player", (await FailureAsync(() => new HttpResponseMessage(HttpStatusCode.NotFound))).Message);
        Assert.Contains("unexpected format", (await FailureAsync(() => Json("<html>"))).Message);
        Assert.Contains("unexpected format", (await FailureAsync(() => Json("{}"))).Message);
    }

    [Theory]
    [InlineData(3, 95, 97, 1)]
    [InlineData(3, 95, 100, 0)]
    [InlineData(3, 95, 95, 3)]
    public void Hand_added_kills_are_not_counted_twice(int pending, int before, int after, int expected) =>
        Assert.Equal(expected, SyncService.StillPending(pending, before, after));
}
