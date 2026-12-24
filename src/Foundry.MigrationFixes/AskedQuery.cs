using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Foundry.MigrationFixes;

/// <summary>
/// A parameter the consumer gives to the query of a call, <c>config.QueryParameters.Channel = channel;</c>, and what a guide that
/// removes it makes of the call: the configuration without this line, or the call without its configuration when it held nothing
/// else; <paramref name="added"/>, the parameters the version adds to this query.
/// </summary>
internal sealed class AskedQuery(AssignmentExpressionSyntax given, SemanticModel model, IReadOnlyList<string> added)
{
    /// <summary>
    /// The call without the parameter this gives; none when its value calls something, when a comment is beside it, when it is
    /// written otherwise, when the call is not one of the client, or when a parameter it does not give may be its new name.
    /// </summary>
    public CallEdits? Without(Asked change)
    {
        if (!given.IsKind(SyntaxKind.SimpleAssignmentExpression) || !Values.IsQuiet(given.Right) || !IsGivenToTheClient() || !added.All(IsGiven))
        {
            return null;
        }
        var edit = given.Parent switch
        {
            LambdaExpressionSyntax { Parent: ArgumentSyntax argument } => WithoutArgument(argument),
            ExpressionStatementSyntax { Parent: BlockSyntax { Parent: LambdaExpressionSyntax { Parent: ArgumentSyntax argument } } block } statement =>
                block.Statements.Count == 1 ? WithoutArgument(argument) : WithoutStatement(statement),
            _ => null,
        };
        return edit is { } made ? new CallEdits(change, ((MemberAccessExpressionSyntax)given.Left).Name.SpanStart, [made]) : null;
    }

    /// <summary>
    /// Whether the method that takes this configuration is of the builder the query is nested in, as Kiota writes them: a method
    /// of the person's may mean something else by a call without it.
    /// </summary>
    private bool IsGivenToTheClient()
    {
        var called = given.FirstAncestorOrSelf<LambdaExpressionSyntax>()?.FirstAncestorOrSelf<InvocationExpressionSyntax>();
        var query = model.GetTypeInfo(((MemberAccessExpressionSyntax)given.Left).Expression).Type?.ContainingType;
        var method = called is null ? default : model.GetSymbolInfo(called);
        var methods = method.Symbol is { } one ? [one] : method.CandidateSymbols;
        return query is not null && !methods.IsDefaultOrEmpty && methods.All(symbol => SymbolEqualityComparer.Default.Equals(symbol.ContainingType, query));
    }

    /// <summary>Whether the same query is given this parameter too, whatever way the code takes: by a statement beside this one, none of which may leave before it.</summary>
    private bool IsGiven(string parameter) => given.Parent?.Parent is BlockSyntax block && !block.DescendantNodes().OfType<ReturnStatementSyntax>().Any()
        && block.Statements.OfType<ExpressionStatementSyntax>().Any(statement => statement.Expression is AssignmentExpressionSyntax { Left: MemberAccessExpressionSyntax other } assigned
            && assigned.IsKind(SyntaxKind.SimpleAssignmentExpression) && other.Name.Identifier.ValueText == parameter
            && other.Expression.IsEquivalentTo(((MemberAccessExpressionSyntax)given.Left).Expression, topLevel: false));

    private static Edit? WithoutArgument(ArgumentSyntax argument)
    {
        if (argument.Parent is not ArgumentListSyntax { Arguments: var arguments } list || !list.IsBare())
        {
            return null;
        }
        var rank = arguments.IndexOf(argument);
        if (rank < arguments.Count - 1)
        {
            return Edit.Remove(argument.SpanStart, arguments[rank + 1].SpanStart);
        }
        return rank == 0 ? Edit.Remove(argument.SpanStart, argument.Span.End) : Edit.Remove(arguments[rank - 1].Span.End, argument.Span.End);
    }

    /// <summary>The configuration without this line, which it must have to itself.</summary>
    private static Edit? WithoutStatement(ExpressionStatementSyntax statement)
    {
        var text = statement.SyntaxTree.GetText();
        var (first, last) = (text.Lines.GetLineFromPosition(statement.SpanStart), text.Lines.GetLineFromPosition(statement.Span.End));
        var alone = string.IsNullOrWhiteSpace(text.ToString(TextSpan.FromBounds(first.Start, statement.SpanStart)) + text.ToString(TextSpan.FromBounds(statement.Span.End, last.End)));
        return alone && statement.IsBare() ? Edit.Remove(first.Start, last.EndIncludingLineBreak) : null;
    }
}
