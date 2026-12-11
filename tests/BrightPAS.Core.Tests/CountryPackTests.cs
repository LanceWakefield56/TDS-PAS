using BrightPAS.Core;

namespace BrightPAS.Core.Tests;

/// <summary>0.45.0 country packs: health number checks, postcodes and phone numbers for NZ, AU, GB and US (pure – nothing applied).</summary>
public class CountryPackTests
{
    [Theory]
    [InlineData("NZ", "ZSC21TN", true)]
    [InlineData("NZ", "ZSC21TX", false)]
    [InlineData("AU", "2123 45670 1", true)]
    [InlineData("AU", "21234567011", true)]      // with the person's number on the card
    [InlineData("AU", "2123456791", false)]      // wrong check digit
    [InlineData("AU", "7123456701", false)]      // must start 2–6
    [InlineData("AU", "8003608166690503", true)] // IHI (Luhn)
    [InlineData("AU", "8003608166690504", false)]
    [InlineData("GB", "943 476 5919", true)]
    [InlineData("GB", "9434765918", false)]
    [InlineData("US", "1EG4-TE5-MK73", true)]
    [InlineData("US", "1EG4-TE5-MS73", false)]   // S is never used
    public void Health_numbers_are_checked_by_country(string country, string id, bool ok) =>
        Assert.Equal(ok, CountryPacks.CheckId(country, id) is null);

    [Theory]
    [InlineData("NZ", "7010", true)]
    [InlineData("AU", "2000", true)]
    [InlineData("AU", "200", false)]
    [InlineData("GB", "SW1A 1AA", true)]
    [InlineData("GB", "m1 1ae", true)]
    [InlineData("GB", "12345", false)]
    [InlineData("US", "10001", true)]
    [InlineData("US", "10001-1234", true)]
    [InlineData("US", "1000", false)]
    public void Postcodes_are_checked_by_country(string country, string postcode, bool ok) =>
        Assert.Equal(ok, CountryPacks.CheckPostcode(country, postcode) is null);

    [Theory]
    [InlineData("NZ", "021 123 4567", "+64211234567", true)]
    [InlineData("NZ", "03 545 1234", "+6435451234", false)]
    [InlineData("AU", "0412 345 678", "+61412345678", true)]
    [InlineData("AU", "02 9123 4567", "+61291234567", false)]
    [InlineData("GB", "07700 900123", "+447700900123", true)]
    [InlineData("US", "(212) 555-0123", "+12125550123", true)]
    [InlineData("US", "011 64 21 123 4567", "+64211234567", false)]
    public void Phone_numbers_use_the_country_dialling_code(string country, string raw, string e164, bool mobile)
    {
        Assert.Equal(e164, CountryPacks.ToE164(raw, country));
        Assert.Equal(mobile, CountryPacks.IsMobile(e164, country));
    }

    [Fact]
    public void Each_country_has_its_emergency_number_and_a_valid_example()
    {
        Assert.Equal(["111", "000", "999", "911"], CountryPacks.All.Select(p => p.Emergency));
        foreach (var p in CountryPacks.All) Assert.Null(CountryPacks.CheckId(p.Country, p.IdExample));
        Assert.Equal("NZ", CountryPacks.For("XX").Country);
    }
}
