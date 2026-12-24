using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Foundry.MigrationFixes;

/// <summary>
/// Finds, in the consumer's code compiled against the client of the version aimed at, the calls the migration guides asked can be
/// applied to, and tells what they become (FR-505). It is a source generator that generates nothing, rather than an analyzer: the
/// compiler runs no analyzer once a method does not compile, and those are the calls looked for. What it finds goes to the report
/// of the compiler, one diagnostic per edit; one more tells that it ran.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class FixGenerator : IIncrementalGenerator
{
    /// <summary>The rule of an edit; its properties are its content.</summary>
    public const string Found = "FoundryFix";

    /// <summary>The rule that tells the code was read.</summary>
    public const string Read = "FoundryFixRead";

    private static readonly DiagnosticDescriptor FoundRule = Rule(Found, "A migration guide applies to a call", "Migration guide {0} applies to {1}:{2}, from {3} to {4}");
    private static readonly DiagnosticDescriptor ReadRule = Rule(Read, "The migration guides were looked for in this code", "The migration guides were looked for in this code");

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var asked = context.AdditionalTextsProvider.Where(file => Path.GetFileName(file.Path) == Asked.File).SelectMany(Asked.In).Collect();
        context.RegisterSourceOutput(context.CompilationProvider.Combine(asked), (output, read) =>
        {
            foreach (var tree in read.Left.SyntaxTrees)
            {
                Edits(read.Left.GetSemanticModel(tree), read.Right, output.CancellationToken).SelectMany(found => Told(tree, found)).ToList().ForEach(output.ReportDiagnostic);
            }
            output.ReportDiagnostic(Diagnostic.Create(ReadRule, Location.None));
        });
    }

    private static IEnumerable<CallEdits> Edits(SemanticModel model, ImmutableArray<Asked> asked, CancellationToken cancellationToken) =>
        asked.IsEmpty ? [] : model.SyntaxTree.GetRoot(cancellationToken).DescendantNodes().SelectMany(node => node switch
        {
            BaseObjectCreationExpressionSyntax creation => Edits(creation, model, asked),
            AssignmentExpressionSyntax { Left: MemberAccessExpressionSyntax parameter } given => Edits(given, parameter, model, asked),
            _ => [],
        });

    private static IEnumerable<CallEdits> Edits(BaseObjectCreationExpressionSyntax creation, SemanticModel model, ImmutableArray<Asked> asked)
    {
        var type = model.GetTypeInfo(creation).Type;
        var changes = asked.Where(change => change.Transformation.Place == GuidedPlace.Body && change.IsOf(type)).ToList();
        return changes.Count == 0 ? [] : new SentObject(creation, model).With(changes);
    }

    private static IEnumerable<CallEdits> Edits(AssignmentExpressionSyntax given, MemberAccessExpressionSyntax parameter, SemanticModel model, ImmutableArray<Asked> asked) =>
        asked.Where(change => change.Transformation is { Place: GuidedPlace.Query, Adds: false } && change.Member == parameter.Name.Identifier.ValueText && change.IsOf(model.GetTypeInfo(parameter.Expression).Type))
            .Select(change => AskedQuery.Without(given, change)).OfType<CallEdits>();

    /// <summary>
    /// The edits of a call, at its line; none in a file whose lines are told as those of another (<c>#line</c>). Its message tells
    /// each one apart: the compiler reports two diagnostics of the same words once, whatever their properties.
    /// </summary>
    private static IEnumerable<Diagnostic> Told(SyntaxTree tree, CallEdits found)
    {
        var place = new TextSpan(found.Place, 0);
        var (own, told) = (tree.GetLineSpan(place), tree.GetMappedLineSpan(place));
        return told.HasMappedPath || own.StartLinePosition != told.StartLinePosition ? [] : found.Edits.Select(edit => Told(found.Change.Rank, tree.FilePath, Number(own.StartLinePosition.Line + 1), edit));
    }

    private static Diagnostic Told(string change, string file, string line, Edit edit)
    {
        var (start, end) = (Number(edit.Span.Start), Number(edit.Span.End));
        return Diagnostic.Create(FoundRule, Location.None, ImmutableDictionary<string, string?>.Empty
            .Add("change", change).Add("file", file).Add("line", line).Add("start", start).Add("end", end).Add("text", edit.Text), change, file, line, start, end);
    }

    private static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);

    /// <summary>A rule the settings and the pragmas of the consumer's code do not silence.</summary>
    private static DiagnosticDescriptor Rule(string id, string title, string message) => new(id, title, message, "Foundry", DiagnosticSeverity.Warning, isEnabledByDefault: true, customTags: WellKnownDiagnosticTags.NotConfigurable);
}
