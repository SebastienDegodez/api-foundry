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
    /// is none, or several. What the code sets once for all calls is no value of one: it often holds the very name, of a header or of a claim.
    /// </summary>
    public static string? For(SemanticModel model, int place, IPropertySymbol member)
    {
        var values = Named(model, place, member.Name).Where(symbol => !IsConstant(symbol, model.Compilation)).ToList();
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

    /// <summary>
    /// Whether it holds what the code says, whoever calls: a constant; a static field or property set once; what is only read and
    /// that the code says is a constant. A static property only read, whose code is in another assembly, may be one.
    /// </summary>
    private static bool IsConstant(ISymbol symbol, Compilation compilation) => symbol switch
    {
        ILocalSymbol local => local.IsConst,
        IFieldSymbol field => field.IsConst || (field.IsReadOnly && (field.IsStatic || IsSetToAConstant(field, compilation))),
        IPropertySymbol { SetMethod: null } property => (property.IsStatic && !IsComputed(property)) || IsSetToAConstant(property, compilation),
        _ => false,
    };

    /// <summary>Whether its code, there to read, computes this property each time it is asked.</summary>
    private static bool IsComputed(IPropertySymbol property) => Declared(property).OfType<PropertyDeclarationSyntax>().Any(declared => declared.Initializer is null);

    /// <summary>Whether the one value the code gives this member where it declares it is a constant.</summary>
    private static bool IsSetToAConstant(ISymbol member, Compilation compilation) => Declared(member).Select(Value).OfType<ExpressionSyntax>()
        .Any(value => compilation.GetSemanticModel(value.SyntaxTree).GetConstantValue(value).HasValue);

    private static IEnumerable<SyntaxNode> Declared(ISymbol member) => member.DeclaringSyntaxReferences.Select(declared => declared.GetSyntax());

    /// <summary>What this declaration sets or answers: <c>= value</c>, <c>=> value</c>, or <c>return value</c> first; none when it does more.</summary>
    private static ExpressionSyntax? Value(SyntaxNode declared) => declared switch
    {
        VariableDeclaratorSyntax field => field.Initializer?.Value,
        PropertyDeclarationSyntax property => property.Initializer?.Value ?? property.ExpressionBody?.Expression ?? property.AccessorList?.Accessors.Select(Answered).FirstOrDefault(),
        _ => null,
    };

    private static ExpressionSyntax? Answered(AccessorDeclarationSyntax read) =>
        read.ExpressionBody?.Expression ?? (read.Body?.Statements.FirstOrDefault() as ReturnStatementSyntax)?.Expression;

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
