using System.Text.RegularExpressions;

namespace BrightPAS.DocGen;

/// <summary>The hand-written text about one table: business rules, retention, history by release.</summary>
/// <param name="Text">The text, without column tables.</param>
/// <param name="Columns">Column descriptions given in a column table.</param>
public sealed record HandNote(string Text, Dictionary<string, string> Columns)
{
    /// <summary>
    /// What the text says about one column. The notes are written as lists such as "LoadNumber (unique, W/S/L/A + date), MachineId → Equipment"
    /// or "NotesCipher – encrypted, At", so the words in brackets or after the dash belong to the column before them.
    /// </summary>
    public string? About(string column)
    {
        if (Columns.TryGetValue(column, out var written)) return written;
        var m = Regex.Match(Text, @"(?<![\w.])" + Regex.Escape(column) + @"(?: \((?<note>[^()]{3,})\)| – (?<note>[^,;)|\n]{3,}))");
        if (!m.Success) return null;
        var note = m.Groups["note"].Value.Trim().TrimEnd('.');
        return char.ToUpperInvariant(note[0]) + note[1..] + ".";
    }
}

/// <summary>
/// Reads docs/data-dictionary-notes.md. Notes for a table are found in four places, because the file grew over many releases:
/// a "## schema.Table" heading, a "- **schema.Table**" line, a "| Table | Purpose |" row under a heading that names the schema,
/// and "Table (columns…)" inside a "## schema – Title" paragraph.
/// </summary>
public sealed partial class HandNotes
{
    private readonly Dictionary<string, HandNote> _tables = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The notes for a table, or null when nobody has written any.</summary>
    public HandNote? For(string fullName) => _tables.GetValueOrDefault(fullName);

    /// <summary>The tables that have hand-written notes, to report notes left behind when a table is renamed.</summary>
    public IEnumerable<string> Tables => _tables.Keys;

    /// <summary>Reads the notes file.</summary>
    public static HandNotes Read(string root)
    {
        var all = new HandNotes();
        var text = File.ReadAllText(Path.Combine(root, "docs/data-dictionary-notes.md")).ReplaceLineEndings("\n");
        foreach (var section in Heading().Split(text).Skip(1)) all.ReadSection(section.Split('\n'));
        return all;
    }

    private void ReadSection(string[] lines)
    {
        if (TableName().Match(lines[0]) is { Success: true } name)
        {
            var columns = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var cells in lines.Where(l => l.StartsWith('|')).Select(l => l.Split('|')).Where(c => c.Length >= 6)) columns[cells[1].Trim()] = cells[4].Trim();
            var heading = lines[0][name.Length..].Trim(' ', '–');
            Add(name.Value, (heading.Length > 0 ? heading + ". " : "") + string.Join('\n', lines.Skip(1).Where(l => !l.StartsWith('|'))).Trim(), columns);
            return;
        }
        foreach (var line in lines.Where(l => l.StartsWith("- **", StringComparison.Ordinal)))
            foreach (Match table in BulletTable().Matches(line)) Add(table.Groups[1].Value, line[2..]);
        var schemas = SchemaInHeading().Match(lines[0]) is { Success: true } s ? [s.Groups[1].Value]
            : SchemaInBrackets().Match(lines[0]) is { Success: true } b ? SchemaNames().Matches(b.Groups[1].Value).Select(m => m.Value).ToArray() : [];
        foreach (var schema in schemas)
        {
            foreach (var cells in lines.Where(l => l.StartsWith('|') && !l.StartsWith("|-", StringComparison.Ordinal)).Select(l => l.Split('|', StringSplitOptions.TrimEntries)).Where(c => c.Length >= 5 && c[1] != "Table"))
                foreach (var table in cells[1].Trim('*', '`').Split(" / ").Where(t => !t.StartsWith('('))) // one row may describe two tables: "Pathways / Entries"
                    Add(schema + "." + table, cells[2] + ". " + cells[3]);
            foreach (var line in lines.Skip(1).Where(l => !l.StartsWith('|') && !l.StartsWith('-')))
                foreach (Match table in ProseTable().Matches(line)) Add(schema + "." + table.Groups[1].Value, table.Groups[2].Value);
        }
    }

    private void Add(string table, string text, Dictionary<string, string>? columns = null)
    {
        columns ??= new(StringComparer.Ordinal);
        if (_tables.TryGetValue(table, out var earlier))
        {
            foreach (var (k, v) in earlier.Columns) columns.TryAdd(k, v);
            text = earlier.Text + "\n\n" + text;
        }
        _tables[table] = new HandNote(text.Trim(), columns);
    }

    [GeneratedRegex(@"^##+ ", RegexOptions.Multiline)] private static partial Regex Heading();
    [GeneratedRegex(@"^\w+\.[A-Z]\w+")] private static partial Regex TableName();
    [GeneratedRegex(@"\*\*(\w+\.[A-Z]\w+):?\*\*")] private static partial Regex BulletTable();
    [GeneratedRegex(@"^([a-z]+) – ")] private static partial Regex SchemaInHeading();
    [GeneratedRegex(@"\(schemas? ([^;,)]*(?:, `[^;)]*)?)")] private static partial Regex SchemaInBrackets();
    [GeneratedRegex(@"[a-z]+")] private static partial Regex SchemaNames();
    // "Table (columns…)" where the columns may themselves contain one level of brackets.
    [GeneratedRegex(@"(?:^|[.;] )([A-Z]\w+) \(((?:[^()]|\([^()]*\))+)\)")] private static partial Regex ProseTable();
}
