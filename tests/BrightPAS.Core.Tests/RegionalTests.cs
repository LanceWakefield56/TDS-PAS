using BrightPAS.Core;

namespace BrightPAS.Core.Tests;

/// <summary>0.44.0 Regional settings: country formats, currency symbols, tax names and time zones (pure checks – nothing applied).</summary>
public class RegionalTests
{
    [Theory]
    [InlineData("NZ", "NZD", "$1,234.50")]
    [InlineData("AU", "AUD", "$1,234.50")]
    [InlineData("GB", "GBP", "£1,234.50")]
    [InlineData("US", "USD", "$1,234.50")]
    [InlineData("NZ", "AUD", "A$1,234.50")]
    [InlineData("NZ", "JPY", "JP¥1,235")]
    public void Money_uses_the_currency_symbol_and_decimals(string country, string currency, string expected) =>
        Assert.Equal(expected, 1234.5m.ToString("C", Regional.Build(country, currency)));

    [Fact]
    public void Dates_follow_the_country()
    {
        var d = new DateTime(2026, 3, 4);
        Assert.EndsWith("4/03/2026", d.ToString("d", Regional.Build("NZ", "NZD"))); // 4/03 on Windows, 04/03 with Linux ICU
        Assert.Equal("04/03/2026", d.ToString("d", Regional.Build("GB", "GBP")));
        Assert.Equal("3/4/2026", d.ToString("d", Regional.Build("US", "USD")));
    }

    [Fact]
    public void New_Zealand_is_the_default()
    {
        Assert.Equal("NZ", Regional.CountryOf("XX").Code);
        Assert.Equal("GST", Regional.CountryOf("NZ").TaxName);
        Assert.Equal("VAT", Regional.CountryOf("GB").TaxName);
    }

    [Fact]
    public void Problems_are_reported_in_plain_words()
    {
        Assert.Empty(Regional.Problems("AU", "AUD", "Australia/Sydney", "GST"));
        Assert.Empty(Regional.Problems("NZ", "NZD", "New Zealand Standard Time", "GST")); // Windows name also accepted
        var e = Regional.Problems("ZZ", "XXX", "Mars/Olympus", " ");
        Assert.Equal(4, e.Count);
    }

    [Fact]
    public void Time_zones_handle_daylight_saving()
    {
        var sydney = NzTime.Find("Australia/Sydney")!;
        var london = NzTime.Find("Europe/London")!;
        Assert.Equal(TimeSpan.FromHours(11), sydney.GetUtcOffset(new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc)));
        Assert.Equal(TimeSpan.FromHours(10), sydney.GetUtcOffset(new DateTime(2026, 7, 15, 0, 0, 0, DateTimeKind.Utc)));
        Assert.Equal(TimeSpan.FromHours(1), london.GetUtcOffset(new DateTime(2026, 7, 15, 0, 0, 0, DateTimeKind.Utc)));
        Assert.Null(NzTime.Find("Nowhere/Land"));
    }
}
