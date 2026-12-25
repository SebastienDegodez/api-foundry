using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Foundry.MigrationFixes;

/// <summary>
/// The construction of an object the consumer sends, <c>new OrderRequest { Amount = amount }</c>, and what the guides make of it:
/// the members they add, written as the last of its members are, and those they remove. Every other character stays as it is.
/// <paramref name="news"/> names the members the version adds to its type.
/// </summary>
internal sealed class SentObject(BaseObjectCreationExpressionSyntax creation, SemanticModel model, IReadOnlyList<string> news)
{
    private const string Blank = " ";

    private readonly InitializerExpressionSyntax? initializer = creation.Initializer;

    /// <summary>
    /// What these changes of its type make of it, each at its place: all of them, or none. A change that lacks a value alone says
    /// so. When it both gains and loses members, each change tells the edits of all: a value whose member is renamed is never
    /// taken away without the new one given, even when the compiler then refuses that one.
    /// </summary>
    public IEnumerable<CallEdits> With(IReadOnlyList<Asked> changes)
    {
        if (initializer is not null && (!initializer.IsKind(SyntaxKind.ObjectInitializerExpression) || initializer.ContainsDirectives))
        {
            return [];
        }
        var removed = changes.Where(change => !change.Transformation.Adds && Given(change.Changed.Name) is not null).ToList();
        var added = changes.Where(change => change.Transformation.Adds && Given(change.Changed.Name) is null).ToList();
        var members = added.Select(change => change.Changed.Name).Distinct().ToList();
        var written = members.Select(Written).OfType<string>().ToList();
        if (written.Count < members.Count)
        {
            return added.Where(change => !IsGivenLater(change.Changed.Name) && !Values.IsNamed(model, creation.SpanStart, change.Changed.Name)).Select(change => new CallEdits(change, Place, []));
        }
        return removed.Count > 0 && news.Any(name => !members.Contains(name) && Given(name) is null) ? [] : Fixed(added, removed, written);
    }

    private IEnumerable<CallEdits> Fixed(List<Asked> added, List<Asked> removed, List<string> written)
    {
        var gone = new HashSet<ExpressionSyntax>(removed.Select(change => Given(change.Changed.Name)!));
        var inserted = added.Count == 0 ? [] : Inserted(written, gone);
        var taken = removed.Select(change => Removed(Given(change.Changed.Name)!, gone)).OfType<Edit>().ToList();
        if (inserted is null || taken.Count < removed.Count)
        {
            return [];
        }
        return added.Select(change => new CallEdits(change, Place, [.. inserted, .. taken]))
            .Concat(removed.Select((change, rank) => new CallEdits(change, Given(change.Changed.Name)!.Left.SpanStart, added.Count == 0 ? [taken[rank]] : [.. inserted, .. taken])));
    }

    /// <summary>Where the compiler refuses an object that lacks a member: its type, or its <c>new</c>.</summary>
    private int Place => creation is ObjectCreationExpressionSyntax { Type: var type } ? type.SpanStart : creation.NewKeyword.SpanStart;

    private AssignmentExpressionSyntax? Given(string member) =>
        initializer?.Expressions.OfType<AssignmentExpressionSyntax>().FirstOrDefault(entry => entry.Left is IdentifierNameSyntax name && name.Identifier.ValueText == member);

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

    /// <summary>Whether the variable this object is put in, and not another of its name, is given the member elsewhere: <c>request.CustomerId = customer;</c>.</summary>
    private bool IsGivenLater(string member)
    {
        var variable = creation.Parent switch
        {
            EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax declared } => model.GetDeclaredSymbol(declared),
            AssignmentExpressionSyntax { Left: IdentifierNameSyntax name } => model.GetSymbolInfo(name).Symbol,
            _ => null,
        };
        return variable is not null && creation.SyntaxTree.GetRoot().DescendantNodes().OfType<AssignmentExpressionSyntax>().Any(assigned =>
            assigned.Left is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax holder } given && given.Name.Identifier.ValueText == member
            && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(holder).Symbol, variable));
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
    private Edit? Removed(AssignmentExpressionSyntax member, HashSet<ExpressionSyntax> gone)
    {
        var (members, commas) = (initializer!.Expressions, initializer.Expressions.GetSeparators().ToList());
        var rank = members.IndexOf(member);
        var comma = rank < commas.Count ? commas[rank] : default;
        return Values.IsQuiet(member.Right) && member.IsBare() && comma.IsBare() ? Without(members, commas, rank, gone) : null;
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
