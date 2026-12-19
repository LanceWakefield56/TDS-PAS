using BrightPAS.Core.Patients;

namespace BrightPAS.Core.Tests;

/// <summary>0.49.0: hospital number prefix per organisation.</summary>
public class PatientNumbersTests
{
    [Theory]
    [InlineData("TDS", true)]
    [InlineData("NHH", true)]
    [InlineData("A1", true)]
    [InlineData("ABCDEF", true)]
    [InlineData("", false)]
    [InlineData("ABCDEFG", false)]
    [InlineData("1AB", false)]
    [InlineData("tds", false)]
    [InlineData("T-S", false)]
    public void Prefixes_are_short_capitals_and_digits_starting_with_a_letter(string prefix, bool ok) => Assert.Equal(ok, PatientNumbers.IsValidPrefix(prefix));

    [Fact]
    public void Default_numbers_are_unchanged() => Assert.Equal("TDS0000123", $"{PatientNumbers.DefaultPrefix}{123:D7}");
}
