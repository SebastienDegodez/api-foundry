using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Foundry.MigrationFixes;

/// <summary>What the person wrote between the words of their code: a comment beside what goes is theirs, and nothing tells what it is about.</summary>
internal static class Trivias
{
    /// <summary>Where the last comment of this list ends; none without a comment.</summary>
    public static int? LastComment(this SyntaxTriviaList trivias) => trivias.Where(trivia => !trivia.IsBlank()).Select(trivia => (int?)trivia.Span.End).LastOrDefault();

    /// <summary>Whether this piece of the tree holds nothing but code and blanks: neither a comment nor a directive, before, in or after its first and last words.</summary>
    public static bool IsBare(this SyntaxNode node) => node.DescendantTrivia(descendIntoTrivia: false).All(IsBlank);

    public static bool IsBare(this SyntaxToken token) => token.LeadingTrivia.All(IsBlank) && token.TrailingTrivia.All(IsBlank);

    public static bool IsBlank(this SyntaxTrivia trivia) => trivia.IsKind(SyntaxKind.WhitespaceTrivia) || trivia.IsKind(SyntaxKind.EndOfLineTrivia);
}
