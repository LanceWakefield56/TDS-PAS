using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace BrightPAS.DocGen;

/// <summary>One web address of the API.</summary>
/// <param name="Permission">Permission constant, "public" when no sign-in is needed, or "signed in" when any account may use it.</param>
/// <param name="Module">The licensed module it belongs to, or empty for the base system.</param>
/// <param name="Calls">The service methods the endpoint calls, so a developer can go straight to the code.</param>
public sealed record Endpoint(string Verb, string Path, string Permission, string Module, string Calls, string File, int Line);

/// <summary>A function that is long enough to need a note but has none.</summary>
public sealed record LongMethod(string Name, string File, int Line, int Length);

/// <summary>Reads facts from the syntax of the source: the API endpoints, and long functions without a note.</summary>
public static partial class CodeFacts
{
    /// <summary>Functions of this many lines or more must have a note that says what they do and why.</summary>
    public const int NoteFromLines = 30;

    private static readonly HashSet<string> Verbs = new(StringComparer.Ordinal) { "MapGet", "MapPost", "MapPut", "MapDelete", "MapPatch" };

    /// <summary>Every endpoint mapped in the web project, in address order.</summary>
    public static List<Endpoint> Endpoints(string root)
    {
        var found = new List<Endpoint>();
        foreach (var file in SourceNotes.Files(root, "*.cs", "src/Platform/BrightPAS.Web"))
        {
            var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(Path.Combine(root, file)));
            foreach (var call in tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                if (call.Expression is not MemberAccessExpressionSyntax { Name.Identifier.Text: var verb } access || !Verbs.Contains(verb)) continue;
                if (call.ArgumentList.Arguments is not [{ Expression: LiteralExpressionSyntax path }, ..]) continue;
                var (prefix, groupRules) = Group(access.Expression, call);
                var rules = Chain(call).Concat(groupRules).ToList();
                var permission = rules.FirstOrDefault(r => r.Name is "RequireAuthorization" or "AllowAnonymous");
                found.Add(new Endpoint(verb[3..].ToUpperInvariant(), prefix + path.Token.ValueText,
                    permission.Name switch { "AllowAnonymous" => "public", "RequireAuthorization" when permission.Args.Length > 0 => permission.Args, "RequireAuthorization" => "signed in", _ => "see code" },
                    rules.FirstOrDefault(r => r.Name == "RequireModule").Args ?? "", ServiceCalls(call), file, call.GetLocation().GetLineSpan().StartLinePosition.Line + 1));
            }
        }
        found.AddRange(AccountingEndpoints(root));
        return [.. found.OrderBy(e => e.Path, StringComparer.Ordinal).ThenBy(e => e.Verb, StringComparer.Ordinal)];
    }

    /// <summary>
    /// The shared accounting library maps its addresses with short helpers – Get("/accounts", ..., Access.View) – because it also runs without
    /// BrightPAS. BrightPAS puts them under /api/accounting with its own permissions (Web/Api/AccountingEndpoints.cs).
    /// </summary>
    private static IEnumerable<Endpoint> AccountingEndpoints(string root)
    {
        foreach (var file in new[] { "src/Modules/BrightPas.Accounting/Endpoints.cs", "src/Modules/BrightPas.Accounting/PlanningEndpoints.cs" })
        {
            var calls = CSharpSyntaxTree.ParseText(File.ReadAllText(Path.Combine(root, file))).GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>()
                // The library's own sign-in and users are only mapped when it runs by itself.
                .Where(c => !c.Ancestors().OfType<IfStatementSyntax>().Any(i => i.Condition.ToString().Contains("SignInMode.Accounts", StringComparison.Ordinal)));
            foreach (var call in calls)
            {
                if (call.Expression is not IdentifierNameSyntax { Identifier.Text: "Get" or "Post" or "Put" or "Delete" } verb) continue;
                if (call.ArgumentList.Arguments is not [{ Expression: LiteralExpressionSyntax path }, _, ..]) continue;
                var access = call.ArgumentList.Arguments.Skip(2).FirstOrDefault()?.ToString() ?? (verb.Identifier.Text == "Get" ? "Access.View" : "Access.Edit");
                yield return new Endpoint(verb.Identifier.Text.ToUpperInvariant(), "/api/accounting" + path.Token.ValueText,
                    access switch { "Access.Manage" => "Permissions.AccManage", "Access.Edit" => "Permissions.AccWriteAny", "Access.Approve" => "Permissions.AccApprove", _ => "Permissions.AccAny" },
                    "AccountingModule.Id", ServiceCalls(call), file, call.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
            }
        }
    }

    /// <summary>Public and internal functions under src that are long and have no note.</summary>
    public static List<LongMethod> LongMethodsWithoutNote(string root)
    {
        var found = new List<LongMethod>();
        foreach (var file in SourceNotes.Files(root, "*.cs", "src"))
        {
            var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(Path.Combine(root, file)));
            foreach (var m in tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>())
            {
                if (!m.Modifiers.Any(x => x.IsKind(SyntaxKind.PublicKeyword) || x.IsKind(SyntaxKind.InternalKeyword))) continue;
                if (m.Modifiers.Any(x => x.IsKind(SyntaxKind.OverrideKeyword)) || HasNote(m)) continue;
                var span = tree.GetLineSpan(m.Span);
                var length = span.EndLinePosition.Line - span.StartLinePosition.Line + 1;
                // A file with one endpoint-mapping function is described by the note on its class.
                if (length < NoteFromLines || m.Identifier.Text.StartsWith("Map", StringComparison.Ordinal)) continue;
                found.Add(new LongMethod(m.Parent is BaseTypeDeclarationSyntax t ? t.Identifier.Text + "." + m.Identifier.Text : m.Identifier.Text, file,
                    m.Identifier.GetLocation().GetLineSpan().StartLinePosition.Line + 1, length));
            }
        }
        return found;
    }

    private static bool HasNote(MethodDeclarationSyntax m) => m.GetLeadingTrivia().Any(t =>
        t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia) || t.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia) || t.IsKind(SyntaxKind.SingleLineCommentTrivia));

    /// <summary>The calls chained after an expression, such as .RequireModule(X).RequireAuthorization(Y).</summary>
    private static IEnumerable<(string Name, string Args)> Chain(ExpressionSyntax start)
    {
        for (SyntaxNode node = start; node.Parent is MemberAccessExpressionSyntax { Parent: InvocationExpressionSyntax next } link; node = next)
            yield return (link.Name.Identifier.Text, string.Join(", ", next.ArgumentList.Arguments.Select(a => a.ToString().Replace("Permissions.", "", StringComparison.Ordinal))));
    }

    /// <summary>The address prefix and rules of the MapGroup variable an endpoint is mapped on; groups may sit inside groups.</summary>
    private static (string Prefix, List<(string Name, string Args)> Rules) Group(ExpressionSyntax receiver, SyntaxNode from)
    {
        if (receiver is not IdentifierNameSyntax { Identifier.Text: var variable }) return ("", []);
        var declared = from.Ancestors().OfType<BlockSyntax>().SelectMany(b => b.DescendantNodes().OfType<VariableDeclaratorSyntax>())
            .LastOrDefault(v => v.Identifier.Text == variable && v.SpanStart < from.SpanStart);
        var map = declared?.Initializer?.Value.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>()
            .FirstOrDefault(i => i.Expression is MemberAccessExpressionSyntax { Name.Identifier.Text: "MapGroup" });
        if (map?.Expression is not MemberAccessExpressionSyntax access) return ("", []);
        var (outer, rules) = Group(access.Expression, map);
        var own = map.ArgumentList.Arguments is [{ Expression: LiteralExpressionSyntax text }, ..] ? text.Token.ValueText : "";
        return (outer + own, [.. Chain(map), .. rules]);
    }

    private static string ServiceCalls(InvocationExpressionSyntax endpoint)
    {
        if (endpoint.ArgumentList.Arguments.Skip(1).FirstOrDefault()?.Expression is not ParenthesizedLambdaExpressionSyntax lambda) return "";
        var services = lambda.ParameterList.Parameters.Where(p => p.Type is not null).ToDictionary(p => p.Identifier.Text, p => p.Type!.ToString(), StringComparer.Ordinal);
        return string.Join(", ", lambda.DescendantNodes().OfType<InvocationExpressionSyntax>()
            .Select(i => i.Expression is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax who, Name.Identifier.Text: var method } && services.TryGetValue(who.Identifier.Text, out var type) && ServiceType().IsMatch(type) ? type + "." + method : null)
            .Where(c => c is not null).Distinct(StringComparer.Ordinal).Take(3));
    }

    [GeneratedRegex(@"(Service|Catalogue|Engine|Store|Importer|Link|Server|Manager)$")] private static partial Regex ServiceType();
}
