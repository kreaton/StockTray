namespace StockTray.Tests;

public sealed class StockSettingsTests : IDisposable
{
    private readonly TempFolder _temp = new();
    public void Dispose() => _temp.Dispose();

    private StockSettings Import(string json)
    {
        File.WriteAllText(_temp.File("import.json"), json);
        return StockSettings.ImportFrom(_temp.File("import.json"));
    }

    private static StockSettings AllChanged() => new()
    {
        Tickers = [new("NOVO-B.CO", 2.5, "Novo")], PollIntervalMinutes = 9, PlaySound = false,
        MarketHomeUrl = "https://a.example/", TickerQuoteUrlTemplate = "https://a.example/%ASIN%",
    };

    [Fact]
    public void Settings_survive_saving_exporting_and_cloning()
    {
        AllChanged().ExportTo(_temp.File("s.json"));
        Assert.Equivalent(AllChanged(), StockSettings.Load(_temp.File("s.json")), strict: true);
        AllChanged().ExportTo(_temp.File("e.json"));
        Assert.Equivalent(AllChanged(), StockSettings.ImportFrom(_temp.File("e.json")), strict: true);
        Assert.Equivalent(AllChanged(), AllChanged().Clone(), strict: true);
    }

    [Fact]
    public void A_clone_has_tickers_of_its_own()
    {
        var settings = AllChanged();
        settings.Clone().Tickers[0].Symbol = "X";
        Assert.Equal("NOVO-B.CO", settings.Tickers[0].Symbol);
    }

    [Fact]
    public void A_missing_or_damaged_file_gives_the_defaults()
    {
        Assert.Equal(3, StockSettings.Load(_temp.File("s.json")).Tickers.Count);
        File.WriteAllText(_temp.File("s.json"), "{ not json");
        Assert.Equal(3, StockSettings.Load(_temp.File("s.json")).Tickers.Count);
    }

    [Fact]
    public void An_import_is_cleaned_up()
    {
        var settings = Import("""
            { "pollIntervalMinutes": 9999, "marketHomeUrl": " ", "tickers": [
              { "symbol": " aapl ", "thresholdPercent": -1, "displayName": null }, { "symbol": "AAPL", "thresholdPercent": 9 },
              null, { "symbol": " " }, { "symbol": "msft", "thresholdPercent": 3 } ] }
            """);
        Assert.Equal([("AAPL", 5d, ""), ("MSFT", 3d, "")], settings.Tickers.Select(t => (t.Symbol, t.ThresholdPercent, t.DisplayName)));
        Assert.Equal(120, settings.PollIntervalMinutes);
        Assert.Equal("https://finance.yahoo.com/", settings.MarketHomeUrl);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    public void Another_file_is_refused(string content) => Assert.Throws<InvalidDataException>(() => Import(content));

    [Fact]
    public void The_symbol_goes_into_the_address()
    {
        var settings = AllChanged();
        Assert.Equal("https://a.example/%5EGSPC", settings.UrlFor("^GSPC"));
        Assert.Equal("https://a.example/", settings.UrlFor(null));
        settings.TickerQuoteUrlTemplate = "";
        Assert.Equal("https://finance.yahoo.com/quote/MSFT/", settings.UrlFor("MSFT"));
    }

    [Fact]
    public void A_ticker_without_a_name_shows_its_symbol()
    {
        Assert.Equal(("X", "X"), (new TickerConfig("X", 5).Label, new TickerConfig("X", 5).MenuLabel));
        Assert.Equal(("Name", "Name (X)"), (new TickerConfig("X", 5, "Name").Label, new TickerConfig("X", 5, "Name").MenuLabel));
    }
}
