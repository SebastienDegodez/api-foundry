using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Foundry.MigrationFixes;

/// <summary>The values a fix writes or drops. None is invented: the value of the example of a guide is of its example.</summary>
internal static class Values
{
    /// <summary>
    /// The name, in the code at this place, of the one value that is this member: a local, a parameter, a field or a property of
    /// its name, whatever its case, which the member takes as it is and which the compiler knows is not null there; none when there
    /// is none, or several. A constant is no value of a call: it often holds the very name, of a header or of a claim.
    /// </summary>
    public static string? For(SemanticModel model, int place, IPropertySymbol member)
    {
        var values = Named(model, place, member.Name).Where(symbol => !IsConstant(symbol)).ToList();
        return values.Count == 1 && Takes(model, place, Written(values[0].Name), member.Type) ? Written(values[0].Name) : null;
    }

    /// <summary>Whether something that holds a value has this name at this place, even one that is not to be given.</summary>
    public static bool IsNamed(SemanticModel model, int place, string member) => Named(model, place, member).Any();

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

    /// <summary>What holds a value under this name and can be read at this place: not a field of the object in a static method.</summary>
    private static IEnumerable<ISymbol> Named(SemanticModel model, int place, string member) =>
        model.LookupSymbols(place).Where(symbol => string.Equals(symbol.Name.TrimStart('_'), member, StringComparison.OrdinalIgnoreCase) && IsValue(symbol, place)
            && (symbol.IsStatic || symbol is not (IFieldSymbol or IPropertySymbol) || !IsInStatic(model.GetEnclosingSymbol(place))));

    /// <summary>Whether this code has no object of its own: it is in a static method, or in a static function of a method.</summary>
    private static bool IsInStatic(ISymbol? code) => code is not (null or INamedTypeSymbol) && (code.IsStatic || IsInStatic(code.ContainingSymbol));

    private static bool IsValue(ISymbol symbol, int place) => symbol switch
    {
        ILocalSymbol local => local.Locations[0].SourceSpan.Start < place,
        IPropertySymbol property => property.GetMethod is not null && !property.IsIndexer,
        IParameterSymbol or IFieldSymbol => true,
        _ => false,
    };

    /// <summary>Whether it holds what the code says, whoever calls: a constant, or a static field set once.</summary>
    private static bool IsConstant(ISymbol symbol) => symbol is ILocalSymbol { IsConst: true } or IFieldSymbol { IsConst: true } or IFieldSymbol { IsStatic: true, IsReadOnly: true };

    /// <summary>
    /// Whether the member takes what this name reads at this place, never null: as the compiler follows it, since a <c>var</c>
    /// says <c>string?</c> of what is not null. Where nulls are not followed (<c>#nullable disable</c>), only a type without null is sure.
    /// </summary>
    private static bool Takes(SemanticModel model, int place, string name, ITypeSymbol member)
    {
        var read = model.GetSpeculativeTypeInfo(place, SyntaxFactory.ParseExpression(name), SpeculativeBindingOption.BindAsExpression);
        return read.Type is { } type && model.Compilation.ClassifyConversion(type, member) is { IsImplicit: true, IsUserDefined: false }
            && (read.Nullability.FlowState == NullableFlowState.NotNull || (type.IsValueType && type.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T));
    }

    private static string Written(string name) => SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : "@" + name;
}
