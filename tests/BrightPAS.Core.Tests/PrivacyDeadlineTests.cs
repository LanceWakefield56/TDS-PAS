using BrightPAS.Core.Privacy;

namespace BrightPAS.Core.Tests;

/// <summary>0.50.0: when privacy requests must be answered, by country.</summary>
public class PrivacyDeadlineTests
{
    [Theory]
    [InlineData(2025, 4, 20)]
    [InlineData(2026, 4, 5)]
    [InlineData(2027, 3, 28)]
    [InlineData(2024, 3, 31)]
    public void Easter_is_right(int y, int m, int d) => Assert.Equal(new DateOnly(y, m, d), PrivacyDeadlines.EasterSunday(y));

    [Fact]
    public void Nz_counts_20_working_days_skipping_weekends_and_the_christmas_break() =>
        Assert.Equal(new DateOnly(2027, 1, 26), PrivacyDeadlines.Due("NZ", new DateOnly(2026, 12, 7)));

    [Fact]
    public void Nz_skips_easter_anzac_and_mondayised_holidays()
    {
        Assert.False(PrivacyDeadlines.IsNzWorkingDay(new DateOnly(2026, 4, 3)));  // Good Friday
        Assert.False(PrivacyDeadlines.IsNzWorkingDay(new DateOnly(2026, 4, 6)));  // Easter Monday
        Assert.False(PrivacyDeadlines.IsNzWorkingDay(new DateOnly(2026, 4, 27))); // ANZAC Day (Sat 25th) Mondayised
        Assert.False(PrivacyDeadlines.IsNzWorkingDay(new DateOnly(2026, 6, 1)));  // King's Birthday
        Assert.False(PrivacyDeadlines.IsNzWorkingDay(new DateOnly(2026, 10, 26))); // Labour Day
        Assert.True(PrivacyDeadlines.IsNzWorkingDay(new DateOnly(2026, 4, 28)));
    }

    [Fact]
    public void Other_countries_use_their_own_periods()
    {
        Assert.Equal(new DateOnly(2026, 2, 28), PrivacyDeadlines.Due("GB", new DateOnly(2026, 1, 31))); // one calendar month
        Assert.Equal(new DateOnly(2026, 3, 3), PrivacyDeadlines.Due("AU", new DateOnly(2026, 2, 1)));
        Assert.Equal(new DateOnly(2026, 3, 3), PrivacyDeadlines.Due("US", new DateOnly(2026, 2, 1)));
        Assert.Contains("HIPAA", PrivacyDeadlines.Rule("US"), StringComparison.Ordinal);
    }
}
