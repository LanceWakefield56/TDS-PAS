namespace BrightPAS.DocGen;

/// <summary>
/// The rule Lance set on 26 December 2026: every build has full code notes and an up-to-date data dictionary.
/// The release script and the tests both call this, so a build with missing notes stops.
/// </summary>
public static class Checker
{
    /// <summary>Everything that is missing or out of date, one line each. Empty means the build may go on.</summary>
    public static List<string> Problems(string root)
    {
        var types = SourceNotes.Read(root);
        var tables = DatabaseModel.Read(root, types);
        var problems = new List<string>();
        problems.AddRange(types.Where(t => t.Note is null).Select(t => $"{t.File}:{t.Line} {t.Kind} {t.Name} needs a /// <summary> note."));
        foreach (var t in tables)
        {
            if (t.Note is null) problems.Add($"Table {t.FullName} needs a note on its class {t.Entity}.");
            problems.AddRange(t.Columns.Where(c => c.Note.Length == 0).Select(c => $"{t.File ?? t.FullName}: column {t.FullName}.{c.Name} needs a note on its property."));
        }
        problems.AddRange(CodeFacts.LongMethodsWithoutNote(root).Select(m => $"{m.File}:{m.Line} {m.Name} is {m.Length} lines long and needs a note that says what it does."));
        problems.AddRange(Pages.ScreenNotes(root).Where(s => s.Note is null).Select(s => $"{s.File} needs a comment at the top that says what the screen does."));
        var known = tables.Select(t => t.FullName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        problems.AddRange(HandNotes.Read(root).Tables.Where(t => !known.Contains(t)).Select(t => $"docs/data-dictionary-notes.md describes {t}, which is not a table."));
        foreach (var (path, text) in Pages.All(root, types, tables, CodeFacts.Endpoints(root)))
        {
            var file = Path.Combine(root, path);
            if (!File.Exists(file) || File.ReadAllText(file).ReplaceLineEndings("\n") != text.ReplaceLineEndings("\n")) problems.Add($"{path} is out of date. Run scripts/generate-docs.sh.");
        }
        return problems;
    }
}
