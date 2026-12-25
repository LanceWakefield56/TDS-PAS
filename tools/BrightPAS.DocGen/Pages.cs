using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ClosedXML.Excel;

namespace BrightPAS.DocGen;

/// <summary>
/// Writes the generated pages: the data dictionary (docs/data-dictionary) and the code guide (docs/code-guide).
/// The text depends only on the source, never on the date or the computer, so the build can compare it with the files in git.
/// </summary>
public static partial class Pages
{
    private const string Generated = "<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->\n\n";

    /// <summary>Every generated file: its path from the repository root and its text.</summary>
    public static SortedDictionary<string, string> All(string root, IReadOnlyList<TypeNote> types, IReadOnlyList<Table> tables, IReadOnlyList<Endpoint> endpoints)
    {
        var pages = new SortedDictionary<string, string>(StringComparer.Ordinal);
        Dictionary(pages, tables);
        CodeGuide(pages, root, types, tables, endpoints);
        return pages;
    }

    /// <summary>The Excel copy of the dictionary: one sheet of tables, one of columns.</summary>
    public static void Excel(string path, IReadOnlyList<Table> tables)
    {
        using var book = new XLWorkbook();
        Sheet(book, "Tables", ["Schema", "Table", "What it holds", "Patient information", "Columns", "Indexes", "Rules and history"],
            tables.Select(t => (string[])[t.Schema, t.Name, t.Note ?? "", t.Holds == "Patient" ? "Yes" : "No link", t.Columns.Count.ToString(CultureInfo.InvariantCulture), string.Join("\n", t.Indexes), t.ExtraNotes ?? ""]));
        Sheet(book, "Columns", ["Schema", "Table", "Column", "Type", "Can be empty", "Key", "Links to", "Values", "Description"],
            tables.SelectMany(t => t.Columns.Select(c => (string[])[t.Schema, t.Name, c.Name, c.Type, c.Nullable ? "Yes" : "No", c.Key ? "Yes" : "", c.Links ?? "", c.Values ?? "", c.Note])));
        book.SaveAs(path);

        static void Sheet(XLWorkbook book, string name, string[] headings, IEnumerable<string[]> rows)
        {
            var sheet = book.AddWorksheet(name);
            for (var i = 0; i < headings.Length; i++) sheet.Cell(1, i + 1).SetValue(headings[i]);
            var row = 2;
            foreach (var cells in rows)
            {
                for (var i = 0; i < cells.Length; i++) sheet.Cell(row, i + 1).SetValue(cells[i]);
                row++;
            }
            sheet.Row(1).Style.Font.Bold = true;
            sheet.Row(1).Style.Fill.BackgroundColor = XLColor.FromHtml("#DCE9F5");
            sheet.SheetView.FreezeRows(1);
            sheet.Range(1, 1, row - 1, headings.Length).SetAutoFilter();
            for (var i = 0; i < headings.Length; i++)
            {
                var wide = headings[i] is "What it holds" or "Rules and history" or "Description" or "Values";
                sheet.Column(i + 1).Width = wide ? 60 : headings[i] is "Indexes" or "Links to" or "Table" or "Column" ? 28 : 16;
                sheet.Column(i + 1).Style.Alignment.WrapText = true;
                sheet.Column(i + 1).Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
            }
        }
    }

    private static void Dictionary(SortedDictionary<string, string> pages, IReadOnlyList<Table> tables)
    {
        var index = new StringBuilder("# Data dictionary\n\n").Append(Generated)
            .Append(CultureInfo.InvariantCulture, $"Every table BrightPAS creates: **{tables.Count} tables, {tables.Sum(t => t.Columns.Count)} columns**, read from the same model the database scripts are made from.\n\n")
            .Append("- **Patient information** is marked Yes when rows are about a patient, directly or through a linked table. Treat those tables as restricted. \"No link\" means no column or key leads to a patient; notes and message text there may still name one, so treat free text with care.\n")
            .Append("- Times (`datetimeoffset`) are stored with their offset and shown in New Zealand time through `NzTime`.\n")
            .Append("- Business rules and history by release are hand-written in [data-dictionary-notes.md](data-dictionary-notes.md) and repeated under each table.\n")
            .Append("- Reporting views and the links between modules are in `src/Installer/BrightPAS.Setup/Database/90-reporting.sql`.\n\n");
        foreach (var schema in tables.GroupBy(t => t.Schema, StringComparer.Ordinal))
        {
            index.Append(CultureInfo.InvariantCulture, $"## [{schema.Key}](data-dictionary/{schema.Key}.md)\n\n| Table | What it holds | Patient information |\n|---|---|---|\n");
            var page = new StringBuilder().Append(CultureInfo.InvariantCulture, $"# Schema `{schema.Key}`\n\n").Append(Generated).Append("[All tables](../data-dictionary.md)\n");
            foreach (var t in schema)
            {
                index.Append(CultureInfo.InvariantCulture, $"| [{t.Name}](data-dictionary/{schema.Key}.md#{(t.Schema + t.Name).ToLowerInvariant()}) | {Cell(t.Note)} | {(t.Holds == "Patient" ? "Yes" : "No link")} |\n");
                page.Append(CultureInfo.InvariantCulture, $"\n## {t.FullName}\n\n{t.Note}\n\n");
                page.Append(CultureInfo.InvariantCulture, $"Patient information: **{(t.Holds == "Patient" ? "Yes" : "No link")}**.");
                if (t.File is not null) page.Append(CultureInfo.InvariantCulture, $" Class `{t.Entity}` in [{Path.GetFileName(t.File)}](../../{t.File}).");
                page.Append("\n\n| Column | Type | Empty? | Description |\n|---|---|---|---|\n");
                foreach (var c in t.Columns)
                {
                    var link = c.Links is not null && !c.Note.Contains(c.Links, StringComparison.Ordinal) ? $" → {c.Links}." : "";
                    page.Append(CultureInfo.InvariantCulture, $"| {(c.Key ? "**" + c.Name + "** (key)" : c.Name)} | {c.Type} | {(c.Nullable ? "Yes" : "No link")} | {Cell(c.Note)}{link}{(c.Values is null ? "" : " Values: " + c.Values + ".")} |\n");
                }
                if (t.Indexes.Count > 0) page.Append('\n').Append(string.Join("\n", t.Indexes.Select(i => "- " + i))).Append('\n');
                if (t.ExtraNotes is { Length: > 0 } extra) page.Append("\n**Rules and history.** ").Append(extra).Append('\n');
            }
            index.Append('\n');
            pages[$"docs/data-dictionary/{schema.Key}.md"] = page.ToString();
        }
        pages["docs/data-dictionary.md"] = index.ToString();
    }

    private static void CodeGuide(SortedDictionary<string, string> pages, string root, IReadOnlyList<TypeNote> types, IReadOnlyList<Table> tables, IReadOnlyList<Endpoint> endpoints)
    {
        var index = new StringBuilder("# Code guide\n\n").Append(Generated)
            .Append("One page per project: what each file and class is for, its tables and its web addresses. Start with [the developer guide](../developer-guide.md) for how it all fits together.\n\n")
            .Append(CultureInfo.InvariantCulture, $"- [All {endpoints.Count} web addresses (API)](api.md): permission, module and the code behind each\n- [Screens](screens.md): what each screen file does\n- [Data dictionary](../data-dictionary.md)\n\n| Project | Files | What it is |\n|---|---|---|\n");
        foreach (var project in types.GroupBy(t => Folder(t.File), StringComparer.Ordinal).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var name = project.Key.Split('/')[^1];
            var modules = project.Where(t => t.Name.EndsWith("Module", StringComparison.Ordinal) && t.File.StartsWith("src/Modules/", StringComparison.Ordinal) && t.Note is not null).Select(t => t.Note!).ToList();
            var about = modules.Count > 0 ? string.Join(" ", modules) : About.Project(name);
            index.Append(CultureInfo.InvariantCulture, $"| [{name}]({name}.md) | {project.Select(t => t.File).Distinct(StringComparer.Ordinal).Count()} | {Cell(about)} |\n");
            var page = new StringBuilder().Append(CultureInfo.InvariantCulture, $"# {name}\n\n").Append(Generated).Append("[All projects](README.md)\n\n").Append(about).Append('\n');
            foreach (var file in project.GroupBy(t => t.File, StringComparer.Ordinal))
            {
                page.Append(CultureInfo.InvariantCulture, $"\n## [{file.Key[(project.Key.Length + 1)..]}](../../{file.Key})\n\n| Name | Kind | Note |\n|---|---|---|\n");
                foreach (var t in file) page.Append(CultureInfo.InvariantCulture, $"| {t.Name} | {t.Kind} | {Cell(t.Note)} |\n");
            }
            var own = tables.Where(t => t.File is { } f && Folder(f) == project.Key).ToList();
            if (own.Count > 0) page.Append("\n## Tables\n\n").Append(string.Join("\n", own.Select(t => $"- [{t.FullName}](../data-dictionary/{t.Schema}.md#{(t.Schema + t.Name).ToLowerInvariant()})"))).Append('\n');
            var services = project.Select(t => t.Name).ToHashSet(StringComparer.Ordinal);
            var used = endpoints.Where(e => e.Calls.Split(", ").Any(c => services.Contains(c.Split('.')[0]))).ToList();
            if (used.Count > 0) page.Append("\n## Web addresses that use this code\n\n").Append(Rows(used));
            pages[$"docs/code-guide/{name}.md"] = page.ToString();
        }
        pages["docs/code-guide/README.md"] = index.ToString();
        pages["docs/code-guide/api.md"] = "# Web addresses (API)\n\n" + Generated
            + "Permission names are constants in `BrightPAS.Identity/Permissions.cs`. \"see code\" means the rule is not written on the endpoint itself; `EndpointSecurityTests` checks the real rules.\n\n" + Rows(endpoints);
        var screens = new StringBuilder("# Screens\n\n").Append(Generated).Append("React files of the web app. `App.tsx` maps addresses to pages; `components/Shell.tsx` holds the menu.\n\n| File | What it does |\n|---|---|\n");
        foreach (var (file, note) in ScreenNotes(root)) screens.Append(CultureInfo.InvariantCulture, $"| [{file[(ClientApp.Length + 1)..]}](../../{file}) | {Cell(note)} |\n");
        pages["docs/code-guide/screens.md"] = screens.ToString();

        static string Rows(IEnumerable<Endpoint> list) => "| Address | Permission | Module | Code |\n|---|---|---|---|\n"
            + string.Concat(list.Select(e => $"| {e.Verb} `{e.Path}` | {Cell(e.Permission)} | {Cell(e.Module)} | {(e.Calls.Length > 0 ? e.Calls : Path.GetFileName(e.File))} |\n"));
    }

    private const string ClientApp = "src/Platform/BrightPAS.Web/ClientApp/src";

    /// <summary>The note at the top of each screen file, or null when there is none.</summary>
    public static IEnumerable<(string File, string? Note)> ScreenNotes(string root) =>
        SourceNotes.Files(root, "*.ts*", ClientApp).Where(f => !f.EndsWith(".d.ts", StringComparison.Ordinal)).Select(f => (f, TopNote(File.ReadLines(Path.Combine(root, f)).Take(40))));

    private static string? TopNote(IEnumerable<string> lines)
    {
        var note = new List<string>();
        foreach (var line in lines.Select(l => l.Trim('\uFEFF', ' ')))
        {
            var comment = line.StartsWith("//", StringComparison.Ordinal) || line.StartsWith("/*", StringComparison.Ordinal) || (note.Count > 0 && line.StartsWith('*'));
            if (comment && !line.Contains("eslint", StringComparison.Ordinal)) note.Add(line.Trim('/', '*', ' '));
            else if (note.Count > 0) break;
        }
        return note.Count == 0 ? null : string.Join(" ", note).Trim();
    }

    /// <summary>The project folder a file belongs to, for example src/Modules/BrightPAS.Modules.Beds.</summary>
    private static string Folder(string file) => string.Join('/', file.Split('/').Take(file.StartsWith("tools/", StringComparison.Ordinal) || file.StartsWith("src/Gateway", StringComparison.Ordinal) && file.Split('/').Length < 4 ? 2 : 3));

    /// <summary>Makes text safe inside a Markdown table.</summary>
    private static string Cell(string? text) => (text ?? "").Replace("|", "\\|", StringComparison.Ordinal).Replace("<", "&lt;", StringComparison.Ordinal).ReplaceLineEndings(" ");

}

/// <summary>One line about each project that is not a module.</summary>
public static class About
{
    private static readonly Dictionary<string, string> Projects = new(StringComparer.Ordinal)
    {
        ["BrightPAS.Core"] = "The base every module uses: database set-up, audit trail, settings, NZ time, organisation and hospitals, and the contracts modules use to talk to each other.",
        ["BrightPAS.Identity"] = "Staff accounts, sign-in, two-step codes, roles and the list of permissions.",
        ["BrightPAS.Licensing"] = "Signs and reads licences, and decides which modules may be used.",
        ["BrightPAS.Messaging"] = "Reads and writes HL7 v2 messages. No database.",
        ["BrightPAS.Shared"] = "Small code shared by Setup, the web app and the gateway, such as which tables belong to which module.",
        ["BrightPAS.Web"] = "The web app: API endpoints, background workers, PDFs, security, links between modules, demonstration data and the React screens (ClientApp).",
        ["BrightPAS.Gateway"] = "The patient gateway: a small public server that passes only patient pages on to BrightPAS.",
        ["BrightPAS.Setup"] = "Setup.exe: checks the server, installs or upgrades BrightPAS, runs database scripts, and has the support and recovery tools.",
        ["BrightPAS.TestBot"] = "The test robot: signs in as each role, opens every screen, runs scenarios and attack tests, and writes a report.",
        ["BrightPAS.LicenceManager"] = "The vendor's tool that makes licences. Never given to customers.",
        ["BrightPAS.LicenceServer"] = "The vendor's activation service.",
        ["BrightPAS.LoadTest"] = "Acts as many staff at once and reports speed.",
        ["BrightPAS.DocGen"] = "Makes the data dictionary and this code guide, and stops a build when notes are missing.",
        ["dev-e2e"] = "Small tools for developers to run BrightPAS against a local database.",
    };

    /// <summary>The line for a project, or an empty text for a module (modules describe themselves).</summary>
    public static string Project(string name) => Projects.GetValueOrDefault(name, "");
}
