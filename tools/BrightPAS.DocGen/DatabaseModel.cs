using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace BrightPAS.DocGen;

/// <summary>One column as BrightPAS creates it in SQL Server.</summary>
/// <param name="Links">The table this column points to (schema.Table), or null.</param>
/// <param name="Values">For a fixed list of choices: the stored values and their names.</param>
/// <param name="NoteSource">Where the description came from: code, notes, link, common or none.</param>
public sealed record Column(string Name, string Type, bool Nullable, bool Key, string? Links, string? Values, string Note, string NoteSource);

/// <summary>One database table with everything the dictionary prints about it.</summary>
/// <param name="Entity">The C# class stored in the table, or null for a table without a class.</param>
/// <param name="Holds">"Patient" when rows are about a patient directly or through a linked table, otherwise "Other".</param>
/// <param name="ExtraNotes">Hand-written rules and history from docs/data-dictionary-notes.md.</param>
public sealed record Table(string Schema, string Name, string? Entity, string? File, int Line, string? Note, List<Column> Columns, List<string> Indexes, string Holds, string? ExtraNotes)
{
    /// <summary>The table's full name, schema.Table.</summary>
    public string FullName => Schema + "." + Name;
}

/// <summary>
/// Reads the tables from the Entity Framework models of every module: the same models the migrations and Setup scripts are made from.
/// No database is needed. Links between modules are read from 90-reporting.sql, because EF only knows links inside one module.
/// </summary>
public static partial class DatabaseModel
{
    /// <summary>Every table of the core system and all modules, sorted by schema and name.</summary>
    public static List<Table> Read(string root, IReadOnlyList<TypeNote> types)
    {
        var byName = types.GroupBy(t => t.Namespace + "." + t.Name, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        var notes = HandNotes.Read(root);
        var crossLinks = CrossModuleLinks(root);
        var tables = new Dictionary<string, Table>(StringComparer.OrdinalIgnoreCase);
        foreach (var context in Contexts())
            using (context)
            {
                var model = context.GetService<IDesignTimeModel>().Model;
                foreach (var table in model.GetRelationalModel().Tables)
                {
                    var name = (table.Schema ?? "dbo") + "." + table.Name;
                    if (!tables.ContainsKey(name)) tables[name] = Describe(table, byName, notes, crossLinks);
                }
            }
        return MarkPatientTables([.. tables.Values.OrderBy(t => t.Schema, StringComparer.Ordinal).ThenBy(t => t.Name, StringComparer.Ordinal)]);
    }

    /// <summary>Creates every module's DbContext through its design-time factory, exactly as `dotnet ef` does.</summary>
    private static IEnumerable<DbContext> Contexts()
    {
        foreach (var dll in Directory.EnumerateFiles(AppContext.BaseDirectory, "BrightP*.dll")
            // "BrightPas.Accounting" is the shared accounting library: same product, but its name is spelt differently.
            .Where(f => Path.GetFileName(f).StartsWith("BrightPAS.", StringComparison.OrdinalIgnoreCase)).Order(StringComparer.Ordinal))
        {
            // The Windows service hosts and tools hold no tables; every module assembly is loaded.
            var assembly = Assembly.LoadFrom(dll);
            foreach (var type in assembly.GetTypes().Where(t => !t.IsAbstract))
                foreach (var contract in type.GetInterfaces().Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IDesignTimeDbContextFactory<>)))
                {
                    var context = (DbContext)contract.GetMethod("CreateDbContext")!.Invoke(Activator.CreateInstance(type), [Array.Empty<string>()])!;
                    // The accounting library can also keep its books in SQLite when it runs by itself; those tables are not part of BrightPAS.
                    if (string.Equals(context.Database.ProviderName, Core.Data.PasDatabase.SqlServerProviderName, StringComparison.Ordinal)) yield return context;
                }
        }
    }

    private static Table Describe(ITable table, Dictionary<string, TypeNote> types, HandNotes notes, Dictionary<string, string> crossLinks)
    {
        var schema = table.Schema ?? "dbo";
        var full = schema + "." + table.Name;
        var entity = table.EntityTypeMappings.Select(m => m.TypeBase).Aggregate((first, _) => first);
        types.TryGetValue(entity.ClrType.FullName?.Replace('+', '.') ?? "", out var source);
        var keys = table.PrimaryKey?.Columns.Select(c => c.Name).ToHashSet(StringComparer.Ordinal) ?? [];
        var links = table.ForeignKeyConstraints.Where(f => f.Columns.Count == 1)
            .GroupBy(f => f.Columns[0].Name, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => (g.First().PrincipalTable.Schema ?? "dbo") + "." + g.First().PrincipalTable.Name, StringComparer.Ordinal);
        var hand = notes.For(full);
        var columns = new List<Column>();
        foreach (var column in table.Columns)
        {
            var property = column.PropertyMappings is [var mapping, ..] ? mapping.Property : null;
            var link = links.GetValueOrDefault(column.Name) ?? crossLinks.GetValueOrDefault(full + "." + column.Name);
            var (note, from) = ColumnNote(column.Name, property, types, hand, link);
            columns.Add(new Column(column.Name, column.StoreType, column.IsNullable, keys.Contains(column.Name), link, Values(property), note, from));
        }
        // Key first, then the order the class declares them: EF sorts alphabetically otherwise.
        var order = entity.ClrType.GetProperties().Select((p, i) => (p.Name, i)).GroupBy(p => p.Name, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First().i, StringComparer.Ordinal);
        columns = [.. columns.OrderByDescending(c => c.Key).ThenBy(c => order.GetValueOrDefault(c.Name, int.MaxValue))];
        var indexes = table.Indexes.Select(i => (i.IsUnique ? "Unique: " : "Index: ") + string.Join(", ", i.Columns.Select(c => c.Name)) + (i.Filter is { } f ? $" (only rows where {f})" : ""))
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        return new Table(schema, table.Name, entity.ClrType.Name, source?.File, source?.Line ?? 0, source?.Note ?? (source is null ? hand?.Text : null), columns, indexes, "Other", hand?.Text);
    }

    private static (string, string) ColumnNote(string column, IProperty? property, Dictionary<string, TypeNote> types, HandNote? hand, string? link)
    {
        // Look through base classes too, so an inherited property keeps the note written on the base class.
        for (var t = property?.DeclaringType.ClrType; t is not null && t != typeof(object); t = t.BaseType)
            if (types.TryGetValue(t.FullName?.Replace('+', '.') ?? "", out var source) && source.Members.TryGetValue(property!.Name, out var note))
                return (note, "code");
        if (hand?.About(column) is { } written) return (written, "notes");
        if (CommonColumns.Find(column) is { } common) return (common, "common");
        if (link is not null) return ("Link to " + link + ".", "link");
        return ("", "none");
    }

    /// <summary>The stored values of a fixed list, for example "1 = RestHome; 2 = Hospital", or just the names when names are stored.</summary>
    private static string? Values(IProperty? property)
    {
        if (property is null) return null;
        var type = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
        if (!type.IsEnum) return null;
        var asText = property.GetTypeMapping().Converter?.ProviderClrType == typeof(string);
        var names = Enum.GetNames(type);
        return asText ? string.Join(", ", names)
            : string.Join("; ", names.Select(n => Convert.ToInt64(Enum.Parse(type, n), System.Globalization.CultureInfo.InvariantCulture) + " = " + n));
    }

    /// <summary>Links between modules: table.column → table, from the usp_EnsureForeignKey calls in the reporting script.</summary>
    private static Dictionary<string, string> CrossModuleLinks(string root)
    {
        var sql = File.ReadAllText(Path.Combine(root, "src/Installer/BrightPAS.Setup/Database/90-reporting.sql"));
        var links = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match m in EnsureKey().Matches(sql))
            links[Clean(m.Groups[1].Value) + "." + m.Groups[2].Value] = Clean(m.Groups[3].Value);
        return links;
        static string Clean(string s) => s.Replace("[", "", StringComparison.Ordinal).Replace("]", "", StringComparison.Ordinal);
    }

    /// <summary>A table is about patients when it has a patient column or points, step by step, to one that does.</summary>
    private static List<Table> MarkPatientTables(List<Table> tables)
    {
        var patient = tables.Where(t => t.Schema == "patients" && t.Columns.Any(c => c.Name is "Nhi" or "PatientId") || t.FullName == "patients.Patients"
            || t.Columns.Any(c => c.Name.Contains("PatientId", StringComparison.Ordinal) || c.Name is "Nhi")).Select(t => t.FullName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (var grew = true; grew;)
        {
            grew = false;
            foreach (var t in tables.Where(t => !patient.Contains(t.FullName)))
                if (t.Columns.Any(c => c.Links is { } l && patient.Contains(l) || PointsByName(t, c))) grew |= patient.Add(t.FullName);
        }
        return [.. tables.Select(t => patient.Contains(t.FullName) ? t with { Holds = "Patient" } : t)];
        // Some tables have no foreign key but a column named after the class it points to, such as "PregnancyId" to MatPregnancy.
        bool PointsByName(Table t, Column c) => c.Name.Length > 4 && c.Name.EndsWith("Id", StringComparison.Ordinal) && c.Type == "uniqueidentifier"
            && tables.Any(o => o.Schema == t.Schema && o.FullName != t.FullName && patient.Contains(o.FullName) && o.Entity?.EndsWith(c.Name[..^2], StringComparison.Ordinal) == true);
    }

    [GeneratedRegex(@"usp_EnsureForeignKey\]?\s+N'[^']+',\s*N'([^']+)',\s*N'([^']+)',\s*N'([^']+)'")] private static partial Regex EnsureKey();
}
