using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace BrightPAS.DocGen;

/// <summary>One type (class, record, interface, struct or enum) found in the source, with its note.</summary>
/// <param name="Name">Name without the namespace; nested types are written Outer.Inner.</param>
/// <param name="Kind">class, record, interface, struct or enum.</param>
/// <param name="File">Path from the repository root, with forward slashes.</param>
/// <param name="Line">Line of the declaration, counted from 1.</param>
/// <param name="Note">The summary as plain text, or null when the type has no summary.</param>
public sealed record TypeNote(string Namespace, string Name, string Kind, string File, int Line, string? Note)
{
    /// <summary>Notes on the type's properties, keyed by property name. Properties without a note are absent.</summary>
    public Dictionary<string, string> Members { get; } = new(StringComparer.Ordinal);
}

/// <summary>
/// Reads the notes (/// summaries) straight from the C# source files. The source is read rather than compiled XML files so that
/// the build needs no extra switches and the notes stay in one place: next to the code.
/// </summary>
public static partial class SourceNotes
{
    /// <summary>Reads every hand-written C# file under src and tools. Generated migrations are left out.</summary>
    public static List<TypeNote> Read(string root)
    {
        var found = new List<TypeNote>();
        foreach (var file in Files(root, "*.cs", "src", "tools"))
        {
            var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(Path.Combine(root, file)));
            foreach (var type in tree.GetRoot().DescendantNodes().OfType<BaseTypeDeclarationSyntax>())
                found.Add(ReadType(type, file));
        }
        return found;
    }

    /// <summary>Source files under the given folders as repository paths, leaving out build output, packages and generated migrations.</summary>
    public static IEnumerable<string> Files(string root, string pattern, params string[] folders) =>
        folders.SelectMany(f => Directory.EnumerateFiles(Path.Combine(root, f), pattern, SearchOption.AllDirectories))
            .Select(f => Path.GetRelativePath(root, f).Replace('\\', '/'))
            .Where(f => !Skipped().IsMatch(f))
            .Order(StringComparer.Ordinal);

    private static TypeNote ReadType(BaseTypeDeclarationSyntax type, string file)
    {
        var name = string.Join('.', type.AncestorsAndSelf().OfType<BaseTypeDeclarationSyntax>().Reverse().Select(t => t.Identifier.Text));
        var ns = type.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().FirstOrDefault()?.Name.ToString() ?? "";
        var kind = type switch
        {
            RecordDeclarationSyntax => "record",
            InterfaceDeclarationSyntax => "interface",
            EnumDeclarationSyntax => "enum",
            StructDeclarationSyntax => "struct",
            _ => "class",
        };
        var line = type.Identifier.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
        var doc = Doc(type);
        var note = new TypeNote(ns, name, kind, file, line, Summary(doc));
        // Positional records describe their properties with <param> notes.
        foreach (var p in doc?.Elements("param") ?? [])
            if (p.Attribute("name")?.Value is { } pn && Plain(p) is { Length: > 0 } text) note.Members[pn] = text;
        if (type is TypeDeclarationSyntax withMembers)
            foreach (var property in withMembers.Members.OfType<PropertyDeclarationSyntax>())
                if (Summary(Doc(property)) is { } text) note.Members[property.Identifier.Text] = text;
        return note;
    }

    private static XElement? Doc(SyntaxNode node)
    {
        var lines = node.GetLeadingTrivia()
            .Where(t => t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia) || t.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia))
            .SelectMany(t => t.ToFullString().Split('\n'))
            .Select(l => l.Trim().TrimStart('/').Trim());
        var xml = string.Join('\n', lines);
        if (xml.Length == 0) return null;
        try { return XElement.Parse("<doc>" + xml + "</doc>"); }
        catch (System.Xml.XmlException) { return null; }
    }

    private static string? Summary(XElement? doc) => doc?.Element("summary") is { } s && Plain(s) is { Length: > 0 } text ? text : null;

    /// <summary>Turns a note into one line of plain text; references such as see cref become the name they point to.</summary>
    private static string Plain(XElement element)
    {
        var text = string.Concat(element.Nodes().Select(n => n switch
        {
            XText t => t.Value,
            XElement e when e.Attribute("cref") is { } c => c.Value,
            XElement e when e.Attribute("name") is { } c => c.Value,
            XElement e => Plain(e),
            _ => "",
        }));
        return Spaces().Replace(text, " ").Trim();
    }

    [GeneratedRegex(@"(^|/)(Migrations|bin|obj|node_modules|wwwroot|dist)/")] private static partial Regex Skipped();
    [GeneratedRegex(@"\s+")] private static partial Regex Spaces();
}
