using System.Globalization;
using System.Net;
using System.Net.Http;

namespace StockTray.Tests;

public class YahooFinanceClientTests
{
    private static async Task<Quote> Get(string json, HttpStatusCode status = HttpStatusCode.OK)
    {
        using var client = new YahooFinanceClient(new FakeHttp(_ => FakeHttp.Json(json, status)));
        return await client.GetQuoteAsync("AAPL");
    }

    private static string Meta(string meta) => $$"""{ "chart": { "error": null, "result": [ { "meta": { {{meta}} } } ] } }""";

    [Theory]
    [InlineData("\"regularMarketPrice\": 110, \"previousClose\": 100, \"chartPreviousClose\": 50", 10)]
    [InlineData("\"regularMarketPrice\": 90, \"chartPreviousClose\": 100", -10)]
    [InlineData("\"regularMarketPrice\": 90", 0)]
    public async Task The_change_is_against_the_best_known_close(string meta, double percent)
    {
        var quote = await Get(Meta(meta));
        Assert.True(quote.Success);
        Assert.Equal(percent, quote.ChangePercent, 6);
    }

    [Theory]
    [InlineData("""{ "chart": { "result": null, "error": { "description": "No data found, symbol may be delisted" } } }""", "No data found, symbol may be delisted")]
    [InlineData("""{ "chart": { "result": [], "error": null } }""", "No data returned")]
    [InlineData("""{ "chart": { "result": [ { "meta": { "regularMarketPrice": null } } ] } }""", "Price unavailable")]
    public async Task Problems_are_reported_for_the_one_symbol(string json, string error) => Assert.Equal(error, (await Get(json)).Error);

    [Fact]
    public async Task Broken_answers_and_connections_never_throw()
    {
        Assert.Equal("HTTP 429", (await Get("", HttpStatusCode.TooManyRequests)).Error);
        Assert.False((await Get("<html>")).Success);
        using var offline = new YahooFinanceClient(new FakeHttp(_ => throw new HttpRequestException("offline")));
        Assert.Equal("offline", (await offline.GetQuoteAsync("AAPL")).Error);
    }

    [Fact]
    public async Task Symbols_are_escaped_in_the_address()
    {
        var http = new FakeHttp(_ => FakeHttp.Json("{}"));
        using var client = new YahooFinanceClient(http);
        await client.GetQuoteAsync("^GSPC");
        Assert.Contains("/chart/%5EGSPC?", http.Requests[0].Url);
    }

    [Theory]
    [InlineData(1.234, "+1.23%")]
    [InlineData(0, "0.00%")]
    [InlineData(-5, "-5.00%")]
    public void Changes_are_shown_with_their_sign(double value, string text)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Assert.Equal(text, TrayApplicationContext.FormatPercent(value));
    }

    [Fact]
    public void A_previous_close_of_zero_is_no_change() => Assert.Equal(0, new Quote { Symbol = "X", Price = 5 }.ChangePercent);
}
