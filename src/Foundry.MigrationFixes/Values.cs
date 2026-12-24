using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Foundry.MigrationFixes;

/// <summary>The values a fix writes or drops. None is invented: the value of the example of a guide is of its example.</summary>
internal static class Values
{
    /// <summary>
    /// The name, in the code at this place, of the one value that is this member: a local, a parameter, a field or a property of
    /// its name, whatever its case, which the member takes as it is and which is never null; none when there is none, or several.
    /// </summary>
    public static string? For(SemanticModel model, int place, IPropertySymbol member)
    {
        var named = model.LookupSymbols(place).Where(symbol => string.Equals(symbol.Name.TrimStart('_'), member.Name, StringComparison.OrdinalIgnoreCase)).Where(symbol => IsValue(symbol, place)).ToList();
        return named.Count == 1 && TypeOf(named[0]) is { } type && Takes(model.Compilation, type, member.Type) ? Written(named[0].Name) : null;
    }

    /// <summary>Whether this value can go without a call going with it: a name, a literal, or a member of one.</summary>
    public static bool IsQuiet(ExpressionSyntax value) => value switch
    {
        IdentifierNameSyntax or LiteralExpressionSyntax or ThisExpressionSyntax or PredefinedTypeSyntax => true,
        MemberAccessExpressionSyntax member => IsQuiet(member.Expression),
        ParenthesizedExpressionSyntax inner => IsQuiet(inner.Expression),
        PostfixUnaryExpressionSyntax forgiven when forgiven.IsKind(SyntaxKind.SuppressNullableWarningExpression) => IsQuiet(forgiven.Operand),
        PrefixUnaryExpressionSyntax negative when negative.IsKind(SyntaxKind.UnaryMinusExpression) => IsQuiet(negative.Operand),
        _ => false,
    };

    private static bool IsValue(ISymbol symbol, int place) => symbol switch
    {
        ILocalSymbol local => local.Locations[0].SourceSpan.Start < place,
        IPropertySymbol property => property.GetMethod is not null && !property.IsIndexer,
        IParameterSymbol or IFieldSymbol => true,
        _ => false,
    };

    private static ITypeSymbol? TypeOf(ISymbol symbol) => symbol switch
    {
        ILocalSymbol local => local.Type,
        IParameterSymbol parameter => parameter.Type,
        IFieldSymbol field => field.Type,
        IPropertySymbol property => property.Type,
        _ => null,
    };

    private static bool Takes(Compilation compilation, ITypeSymbol type, ITypeSymbol member) =>
        type.NullableAnnotation != NullableAnnotation.Annotated && type.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T
        && compilation.ClassifyConversion(type, member) is { IsImplicit: true, IsUserDefined: false };

    private static string Written(string name) => SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : "@" + name;
}
