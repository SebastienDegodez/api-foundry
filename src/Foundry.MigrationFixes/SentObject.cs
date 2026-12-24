using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Foundry.MigrationFixes;

/// <summary>
/// The construction of an object the consumer sends, <c>new OrderRequest { Amount = amount }</c>, and what the guides make of it:
/// the members they add, written as the last of its members are, and those they remove. Every other character stays as it is.
/// </summary>
internal sealed class SentObject(BaseObjectCreationExpressionSyntax creation, SemanticModel model)
{
    private const string Blank = " ";

    private readonly InitializerExpressionSyntax? initializer = creation.Initializer;

    /// <summary>What these changes of its type make of it, each at its place.</summary>
    public IEnumerable<CallEdits> With(IReadOnlyList<Asked> changes)
    {
        if (initializer is not null && (!initializer.IsKind(SyntaxKind.ObjectInitializerExpression) || initializer.ContainsDirectives))
        {
            return [];
        }
        var removed = changes.Where(change => !change.Transformation.Adds && Given(change.Member) is not null).ToList();
        var added = changes.Where(change => change.Transformation.Adds && Given(change.Member) is null).ToList();
        var gone = new HashSet<ExpressionSyntax>(removed.Select(change => Given(change.Member)!));
        return Added(added, gone).Concat(removed.Select(change => Removed(change, gone)).OfType<CallEdits>());
    }

    /// <summary>Where the compiler refuses an object that lacks a member: its type, or its <c>new</c>.</summary>
    private int Place => creation is ObjectCreationExpressionSyntax { Type: var type } ? type.SpanStart : creation.NewKeyword.SpanStart;

    private AssignmentExpressionSyntax? Given(string member) =>
        initializer?.Expressions.OfType<AssignmentExpressionSyntax>().FirstOrDefault(entry => entry.Left is IdentifierNameSyntax name && name.Identifier.ValueText == member);

    /// <summary>The members added, all at once, as the compiler refuses the object until it has them all; none when one of them has no value here.</summary>
    private IEnumerable<CallEdits> Added(List<Asked> changes, HashSet<ExpressionSyntax> gone)
    {
        var members = changes.Select(change => change.Member).Distinct().ToList();
        var written = members.Select(Written).OfType<string>().ToList();
        return members.Count > 0 && written.Count == members.Count && Inserted(written, gone) is { } edits
            ? changes.Select(change => new CallEdits(change, Place, edits))
            : [];
    }

    /// <summary><c>CustomerId = customerId</c>; none without a value for it, or when a later line gives it.</summary>
    private string? Written(string member)
    {
        var type = model.GetTypeInfo(creation).Type;
        for (var holder = type; holder is not null; holder = holder.BaseType)
        {
            if (holder.GetMembers(member).OfType<IPropertySymbol>().FirstOrDefault() is { } property)
            {
                return !IsGivenLater(member) && Values.For(model, creation.SpanStart, property) is { } value ? member + " = " + value : null;
            }
        }
        return null;
    }

    /// <summary>Whether the variable this object is put in is given the member elsewhere: <c>request.CustomerId = customer;</c>.</summary>
    private bool IsGivenLater(string member)
    {
        var variable = creation.Parent switch
        {
            EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax declared } => declared.Identifier.ValueText,
            AssignmentExpressionSyntax { Left: IdentifierNameSyntax name } => name.Identifier.ValueText,
            _ => null,
        };
        return variable is not null && creation.SyntaxTree.GetRoot().DescendantNodes().OfType<AssignmentExpressionSyntax>().Any(assigned =>
            assigned.Left is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax holder } given && holder.Identifier.ValueText == variable && given.Name.Identifier.ValueText == member);
    }

    private IReadOnlyList<Edit>? Inserted(List<string> written, HashSet<ExpressionSyntax> gone)
    {
        if (initializer is null)
        {
            return [Edit.Insert(creation.Span.End, " { " + string.Join(", ", written) + " }")];
        }
        var (members, commas) = (initializer.Expressions, initializer.Expressions.GetSeparators().ToList());
        if (members.Count == 0)
        {
            return initializer.IsBare() && initializer.GetLocation().GetLineSpan() is var span && span.StartLinePosition.Line == span.EndLinePosition.Line
                ? [new Edit(Between(initializer.OpenBraceToken, initializer.CloseBraceToken), Blank + string.Join(", ", written) + Blank)]
                : null;
        }
        var last = members.LastIndexOf(member => !gone.Contains(member));
        if (last < 0)
        {
            return null;
        }
        var (member, comma) = (members[last], commas.Count == members.Count ? commas[last] : default);
        if (last < members.Count - 1)
        {
            return members.Skip(last).All(Trivias.IsBare) && commas.Skip(last).All(Trivias.IsBare) ? [Edit.Insert(member.Span.End, "," + Joined(written, member))] : null;
        }
        var end = comma == default ? member.GetLastToken() : comma;
        var comment = end.TrailingTrivia.LastComment();
        if (comment is not null && !IsFirstOfItsLine(member))
        {
            return null;
        }
        if (comma != default)
        {
            return [Edit.Insert(comment ?? end.Span.End, Joined(written, member) + ",")];
        }
        return comment is { } place
            ? [Edit.Insert(member.Span.End, ","), Edit.Insert(place, Joined(written, member))]
            : [Edit.Insert(member.Span.End, "," + Joined(written, member))];
    }

    /// <summary>The members written after this one, each on a line of its own when it is on one.</summary>
    private string Joined(List<string> written, ExpressionSyntax member)
    {
        var gap = IsFirstOfItsLine(member) ? LineBefore(member) : Blank;
        return gap + string.Join("," + gap, written);
    }

    private bool IsFirstOfItsLine(ExpressionSyntax member) => member.GetFirstToken().GetPreviousToken() is var before && LineOf(before.Span.End) < LineOf(member.SpanStart);

    /// <summary>The end of the line before this member and the blanks before it, as the person writes them.</summary>
    private string LineBefore(ExpressionSyntax member)
    {
        var text = creation.SyntaxTree.GetText();
        var line = text.Lines[LineOf(member.SpanStart)];
        var above = text.Lines[line.LineNumber - 1];
        return text.ToString(TextSpan.FromBounds(above.End, above.EndIncludingLineBreak)) + text.ToString(TextSpan.FromBounds(line.Start, member.SpanStart));
    }

    private int LineOf(int place) => creation.SyntaxTree.GetText().Lines.GetLineFromPosition(place).LineNumber;

    /// <summary>
    /// The object without this member; none when its value calls something, which would no longer be called, or when a comment is
    /// beside it. The member goes with its comma; the last one, with the comma before it when none follows it.
    /// </summary>
    private CallEdits? Removed(Asked change, HashSet<ExpressionSyntax> gone)
    {
        var (members, commas) = (initializer!.Expressions, initializer.Expressions.GetSeparators().ToList());
        var member = Given(change.Member)!;
        var rank = members.IndexOf(member);
        var comma = rank < commas.Count ? commas[rank] : default;
        if (!Values.IsQuiet(member.Right) || !member.IsBare() || !comma.IsBare())
        {
            return null;
        }
        return new CallEdits(change, member.Left.SpanStart, [Without(members, commas, rank, gone)]);
    }

    private Edit Without(SeparatedSyntaxList<ExpressionSyntax> members, List<SyntaxToken> commas, int rank, HashSet<ExpressionSyntax> gone)
    {
        if (gone.Count == 1 && members.Count == 1)
        {
            return new Edit(Between(initializer!.OpenBraceToken, initializer.CloseBraceToken), Blank);
        }
        var isLast = rank == members.Count - 1;
        if (!isLast && (rank == 0 || members.Skip(rank).Any(after => !gone.Contains(after))))
        {
            return Edit.Remove(members[rank].SpanStart, members[rank + 1].SpanStart);
        }
        if (rank == 0 || members.Take(rank).All(gone.Contains))
        {
            return Edit.Remove(members[rank].SpanStart, isLast ? members[rank].Span.End : members[rank + 1].SpanStart);
        }
        var comment = commas[rank - 1].TrailingTrivia.LastComment();
        return comment is not null || commas.Count == members.Count
            ? Edit.Remove(comment ?? commas[rank - 1].Span.End, rank < commas.Count ? commas[rank].Span.End : members[rank].Span.End)
            : Edit.Remove(members[rank - 1].Span.End, members[rank].Span.End);
    }

    private static TextSpan Between(SyntaxToken open, SyntaxToken close) => TextSpan.FromBounds(open.Span.End, close.SpanStart);
}
