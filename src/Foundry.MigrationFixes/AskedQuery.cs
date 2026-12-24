using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Foundry.MigrationFixes;

/// <summary>
/// A parameter the consumer gives to the query of a call, <c>config.QueryParameters.Channel = channel;</c>, and what a guide that
/// removes it makes of the call: the configuration without this line, or the call without its configuration when it held nothing else.
/// </summary>
internal static class AskedQuery
{
    /// <summary>The call without the parameter this gives; none when its value calls something, when a comment is beside it, or when it is written otherwise.</summary>
    public static CallEdits? Without(AssignmentExpressionSyntax given, Asked change)
    {
        if (!given.IsKind(SyntaxKind.SimpleAssignmentExpression) || !Values.IsQuiet(given.Right))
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
