namespace BrightPAS.DocGen;

/// <summary>
/// Command line: "write" makes the generated pages, "check" lists missing notes and stops the build (exit code 1),
/// "excel FILE" writes the Excel copy of the data dictionary.
/// </summary>
public static class Program
{
    /// <summary>Runs one command from anywhere inside the repository.</summary>
    public static int Main(string[] args)
    {
        var root = FindRoot();
        if (args is ["check"])
        {
            var problems = Checker.Problems(root);
            foreach (var p in problems) Console.WriteLine(p);
            Console.WriteLine(problems.Count == 0 ? "Notes and data dictionary: complete and up to date." : $"Notes and data dictionary: {problems.Count} problem(s).");
            return problems.Count == 0 ? 0 : 1;
        }
        var types = SourceNotes.Read(root);
        var tables = DatabaseModel.Read(root, types);
        if (args is ["excel", var path])
        {
            Pages.Excel(path, tables);
            Console.WriteLine($"{tables.Count} tables, {tables.Sum(t => t.Columns.Count)} columns written to {path}.");
            return 0;
        }
        if (args is not ["write"])
        {
            Console.WriteLine("Use: write | check | excel <file.xlsx>");
            return 2;
        }
        var pages = Pages.All(root, types, tables, CodeFacts.Endpoints(root));
        // Pages of tables or projects that no longer exist are removed; only generated folders are touched.
        foreach (var folder in new[] { "docs/data-dictionary", "docs/code-guide" })
            if (Directory.Exists(Path.Combine(root, folder)))
                foreach (var old in Directory.EnumerateFiles(Path.Combine(root, folder), "*.md").Where(f => !pages.ContainsKey(folder + "/" + Path.GetFileName(f)))) File.Delete(old);
        foreach (var (file, text) in pages)
        {
            var full = Path.Combine(root, file);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, text);
        }
        Console.WriteLine($"{pages.Count} pages written: {tables.Count} tables, {tables.Sum(t => t.Columns.Count)} columns, {types.Count} classes and other types.");
        return 0;
    }

    /// <summary>The repository folder: the nearest parent that holds BrightPAS.slnx.</summary>
    public static string FindRoot()
    {
        var folder = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(folder, "BrightPAS.slnx")))
            folder = Path.GetDirectoryName(folder) ?? throw new InvalidOperationException("Run this from inside the BrightPAS repository.");
        return folder;
    }
}
