using BrightPAS.Modules.Payments;
using BrightPAS.Web.Localisation;
using BrightPAS.Web.Pdf;

namespace BrightPAS.Web.Tests;

/// <summary>0.46.0 patient documents in the patient's language.</summary>
public class DocTextTests
{
    [Fact]
    public void Document_texts_come_from_the_screen_catalogues()
    {
        Assert.Equal("ESTADO DE CUENTA", DocText.T("es-MX", "STATEMENT")); // Mexico falls back to Spanish
        Assert.Equal("Numéro ST1", DocText.T("fr-FR", "Number {0}", "ST1"));
        Assert.Equal("Unterschrift", DocText.T("de-DE", "Signature"));
        Assert.Equal("TAUĀKI", DocText.T("mi-NZ", "STATEMENT"));
        Assert.Equal("STATEMENT", DocText.T("en-US", "STATEMENT"));
        Assert.Equal("Something not translated", DocText.T("fr-FR", "Something not translated"));
    }

    [Fact]
    public void Every_document_text_is_translated_in_each_printable_language_with_the_same_placeholders()
    {
        var keys = System.Text.Json.JsonSerializer.Deserialize<string[]>(File.ReadAllText(Path.Combine(Root(), "src/Platform/BrightPAS.Web/Localisation/document-texts.json")))!;
        foreach (var lang in DocText.PrintableLanguages.Where(l => !l.StartsWith("en", StringComparison.Ordinal)))
            foreach (var k in keys)
            {
                var v = DocText.T(lang, k);
                var file = Path.Combine(Root(), "src/Platform/BrightPAS.Web/ClientApp/src/i18n/locales", (lang == "es-ES" || lang == "es-MX" ? "es" : lang) + ".json");
                Assert.True(System.Text.Json.JsonDocument.Parse(File.ReadAllText(file)).RootElement.TryGetProperty(k, out _), $"{lang}: '{k}' not translated");
                Assert.Equal(System.Text.RegularExpressions.Regex.Count(k, @"\{\d\}"), System.Text.RegularExpressions.Regex.Count(v, @"\{\d\}"));
            }
    }

    [Fact]
    public void Documents_print_in_the_patients_language_only_when_switched_on_and_printable()
    {
        Assert.Equal("en-NZ", DocText.LanguageFor("es-ES", enabled: false));
        Assert.Equal("es-ES", DocText.LanguageFor("es-ES", enabled: true));
        Assert.Equal("en-NZ", DocText.LanguageFor("zh-CN", enabled: true)); // the PDF font has no Chinese yet
        Assert.Equal("en-NZ", DocText.LanguageFor("ar", enabled: true));
        Assert.Equal("en-NZ", DocText.LanguageFor(null, enabled: true));
        Assert.True(DocText.IsRightToLeft("ar"));
    }

    [Fact]
    public void A_spanish_statement_renders()
    {
        var m = new StatementPdfModel("Clínica", ["Calle 1"], "555 0100", null, null, null, "ST000009", new DateOnly(2026, 12, 1), "Ana López", ["Calle 2"], null,
            [new StatementLine(Guid.NewGuid(), "INV-000001", new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 21), 230m, 30m, 200m)], 200m, 200m, null, null, "es-MX");
        Assert.True(new StatementPdf().Render([m]).Length > 1000);
    }

    private static string Root()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "BrightPAS.slnx"))) d = d.Parent;
        return d!.FullName;
    }
}
