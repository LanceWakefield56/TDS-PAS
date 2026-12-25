using BrightPAS.DocGen;
var root = AppContext.BaseDirectory;
while (!File.Exists(Path.Combine(root, "BrightPAS.slnx"))) root = Path.GetDirectoryName(root)!;
var types = SourceNotes.Read(root);
var tables = DatabaseModel.Read(root, types);
if (args.FirstOrDefault() == "stats") {
 Console.WriteLine($"{tables.Count} tables, {tables.Sum(t=>t.Columns.Count)} columns, no table note {tables.Count(t=>t.Note is null)}");
 foreach (var g in tables.SelectMany(t=>t.Columns).GroupBy(c=>c.NoteSource)) Console.WriteLine(g.Key+" "+g.Count());
 foreach (var g in tables.SelectMany(t=>t.Columns).Where(c=>c.NoteSource=="none").GroupBy(c=>c.Name).OrderByDescending(g=>g.Count()).Take(150)) Console.Write($"{g.Key} {g.Count()}, ");
 Console.WriteLine();
 foreach (var g in types.Where(t=>t.Note is null).GroupBy(t=>t.Kind)) Console.WriteLine(g.Key+" "+g.Count());
 Console.WriteLine(types.Count);
}
if (args.FirstOrDefault() == "gaps") {
 foreach (var t in tables) { var miss=t.Columns.Where(c=>c.NoteSource=="none").ToList(); if (miss.Count==0 && t.Note is not null) continue;
  Console.WriteLine($"{(t.Note is null?"!":"")}{t.Entity}: {string.Join(' ',miss.Select(c=>c.Name+(c.Type=="bit"?"?":"")))}"); }
}
if (args.FirstOrDefault() == "types") {
 foreach (var t in types.Where(t=>t.Note is null)) Console.WriteLine($"{t.Kind}\t{t.File}\t{t.Name}");
}
