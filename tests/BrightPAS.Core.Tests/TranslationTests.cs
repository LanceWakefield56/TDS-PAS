using BrightPAS.Core.Audit;
using BrightPAS.Core.Data;
using BrightPAS.Core.Localisation;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Core.Tests;

/// <summary>0.43.0 Languages: the organisation's own translations.</summary>
public class TranslationTests(SqlServerDatabase database) : IClassFixture<SqlServerDatabase>
{
    private TranslationService Service(PasDbContext db) => new(db, new AuditWriter(db, TimeProvider.System), TimeProvider.System);

    [SqlServerFact]
    public async Task Translations_are_saved_changed_and_removed_per_language()
    {
        var longText = new string('x', 1500) + " end"; // longer than an index key: stored by hash
        await using (var db = new PasDbContext(database.Options))
        {
            var r = await Service(db).SaveAsync("fr-FR", new Dictionary<string, string> { ["Save"] = "Enregistrer", ["Every {0} weeks"] = "Toutes les {0} semaines", [longText] = "long" }, "admin");
            Assert.Empty(r.Errors);
            Assert.Equal(3, r.Saved);
        }
        await using (var db = new PasDbContext(database.Options))
        {
            var svc = Service(db);
            var r = await svc.SaveAsync("fr-FR", new Dictionary<string, string> { ["Save"] = "Sauvegarder", [longText] = "" }, "admin");
            Assert.Equal((1, 1), (r.Saved, r.Removed));
            var fr = await svc.ForLanguageAsync("fr-FR");
            Assert.Equal("Sauvegarder", fr["Save"]);
            Assert.False(fr.ContainsKey(longText));
            Assert.Empty(await svc.ForLanguageAsync("de-DE"));
            Assert.Equal(2, (await svc.CountsAsync())["fr-FR"]);
            Assert.True(await db.AuditEvents.AnyAsync(a => a.Action == "TranslationsSaved"));
        }
    }

    [SqlServerFact]
    public async Task Bad_language_or_lost_placeholders_are_refused()
    {
        await using var db = new PasDbContext(database.Options);
        var svc = Service(db);
        Assert.NotEmpty((await svc.SaveAsync("xx-XX", new Dictionary<string, string> { ["Save"] = "x" }, "admin")).Errors);
        Assert.NotEmpty((await svc.SaveAsync("en-NZ", new Dictionary<string, string> { ["Save"] = "x" }, "admin")).Errors);
        Assert.NotEmpty((await svc.SaveAsync("de-DE", new Dictionary<string, string> { ["Valid until {0}."] = "Gültig bis." }, "admin")).Errors);
        Assert.Empty(await svc.ForLanguageAsync("de-DE"));
    }

    [Fact]
    public void Placeholders_must_match()
    {
        Assert.True(TranslationService.SamePlaceholders("{0} of {1}", "{1} de {0}"));
        Assert.False(TranslationService.SamePlaceholders("{0} of {1}", "{0}"));
        Assert.True(TranslationService.SamePlaceholders("Save", ""));
    }
}
