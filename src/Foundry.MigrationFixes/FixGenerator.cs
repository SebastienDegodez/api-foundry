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

    /// <summary>The rule of a call the guide adds a member to when nothing in scope has its name.</summary>
    public const string NoValue = "FoundryFixNoValue";

    /// <summary>The rule that tells the code was read.</summary>
    public const string Read = "FoundryFixRead";

    private static readonly DiagnosticDescriptor FoundRule = Rule(Found, "A migration guide applies to a call", "Migration guide {0} applies to {1}:{2}, from {3} to {4}");
    private static readonly DiagnosticDescriptor NoValueRule = Rule(NoValue, "No value has the name of the member to add", "Migration guide {0} would apply to {1}:{2} with a value");
    private static readonly DiagnosticDescriptor ReadRule = Rule(Read, "The migration guides were looked for in this code", "The migration guides were looked for in this code");

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var asked = context.AdditionalTextsProvider.Where(file => Path.GetFileName(file.Path) == Migration.File).Select(Migration.In).Collect();
        context.RegisterSourceOutput(context.CompilationProvider.Combine(asked), (output, read) =>
        {
            foreach (var (tree, migration) in read.Left.SyntaxTrees.SelectMany(tree => read.Right.Select(migration => (tree, migration))))
            {
                Edits(read.Left.GetSemanticModel(tree), migration, output.CancellationToken).SelectMany(found => Told(tree, found)).ToList().ForEach(output.ReportDiagnostic);
            }
            output.ReportDiagnostic(Diagnostic.Create(ReadRule, Location.None));
        });
    }

    private static IEnumerable<CallEdits> Edits(SemanticModel model, Migration asked, CancellationToken cancellationToken) =>
        model.SyntaxTree.GetRoot(cancellationToken).DescendantNodes().SelectMany(node => node switch
        {
            BaseObjectCreationExpressionSyntax creation => Edits(creation, model, asked),
            AssignmentExpressionSyntax { Left: MemberAccessExpressionSyntax parameter } given => Edits(given, parameter, model, asked),
            _ => [],
        });

    private static IEnumerable<CallEdits> Edits(BaseObjectCreationExpressionSyntax creation, SemanticModel model, Migration asked)
    {
        var type = model.GetTypeInfo(creation).Type;
        var changes = asked.Changes.Where(change => change.Transformation.Place == GuidedPlace.Body && change.Changed.IsOf(type)).ToList();
        return changes.Count == 0 ? [] : new SentObject(creation, model, [.. asked.AddedTo(type)]).With(changes);
    }

    private static IEnumerable<CallEdits> Edits(AssignmentExpressionSyntax given, MemberAccessExpressionSyntax parameter, SemanticModel model, Migration asked)
    {
        var query = model.GetTypeInfo(parameter.Expression).Type;
        return asked.Changes.Where(change => change.Transformation is { Place: GuidedPlace.Query, Adds: false } && change.Changed.Name == parameter.Name.Identifier.ValueText && change.Changed.IsOf(query))
            .Select(change => new AskedQuery(given, model, [.. asked.AddedTo(query)]).Without(change)).OfType<CallEdits>();
    }

    /// <summary>
    /// The edits of a call, at its line, or that it lacks a value; nothing in a file whose lines are told as those of another (<c>#line</c>). Its message tells
    /// each one apart: the compiler reports two diagnostics of the same words once, whatever their properties.
    /// </summary>
    private static IEnumerable<Diagnostic> Told(SyntaxTree tree, CallEdits found)
    {
        var place = new TextSpan(found.Place, 0);
        var (own, told) = (tree.GetLineSpan(place), tree.GetMappedLineSpan(place));
        if (told.HasMappedPath || own.StartLinePosition != told.StartLinePosition)
        {
            return [];
        }
        var (change, line) = (found.Change.Rank, Number(own.StartLinePosition.Line + 1));
        var call = ImmutableDictionary<string, string?>.Empty.Add("change", change).Add("file", tree.FilePath).Add("line", line);
        return found.Edits.Count == 0
            ? [Diagnostic.Create(NoValueRule, Location.None, call, change, tree.FilePath, line)]
            : found.Edits.Select(edit => Told(call, edit));
    }

    private static Diagnostic Told(ImmutableDictionary<string, string?> call, Edit edit)
    {
        var (start, end) = (Number(edit.Span.Start), Number(edit.Span.End));
        return Diagnostic.Create(FoundRule, Location.None, call.Add("start", start).Add("end", end).Add("text", edit.Text), call["change"], call["file"], call["line"], start, end);
    }

    private static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);

    /// <summary>A rule the settings and the pragmas of the consumer's code do not silence.</summary>
    private static DiagnosticDescriptor Rule(string id, string title, string message) => new(id, title, message, "Foundry", DiagnosticSeverity.Warning, isEnabledByDefault: true, customTags: WellKnownDiagnosticTags.NotConfigurable);
}
