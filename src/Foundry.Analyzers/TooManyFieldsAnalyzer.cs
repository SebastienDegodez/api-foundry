using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Foundry.Analyzers;

/// <summary>
/// FA001: a class, record or struct holds at most two instance fields; static and constant ones are excluded.
/// Auto-property backing fields and field-like events count, as both store state in an instance field.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class TooManyFieldsAnalyzer : DiagnosticAnalyzer
{
    private const int MaximumFields = 2;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        ImmutableArray.Create(Descriptors.TooManyFields);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        var count = InstanceFields(type);
        if (count <= MaximumFields)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            Descriptors.TooManyFields, type.Locations[0], type.Name, count));
    }

    private static int InstanceFields(INamedTypeSymbol type)
    {
        if (type.TypeKind == TypeKind.Enum || type.TypeKind == TypeKind.Interface || type.TypeKind == TypeKind.Delegate)
        {
            return 0;
        }

        var members = type.GetMembers();
        var fields = members.OfType<IFieldSymbol>().Where(field => !field.IsStatic && !field.IsConst).ToList();
        var eventsWithoutField = members.OfType<IEventSymbol>().Where(IsFieldLikeInstanceEvent)
            .Count(declared => !fields.Any(field => SymbolEqualityComparer.Default.Equals(field.AssociatedSymbol, declared)));
        return fields.Count + eventsWithoutField;
    }

    private static bool IsFieldLikeInstanceEvent(IEventSymbol declared) =>
        !declared.IsStatic && !declared.IsAbstract && !declared.IsExtern
        && declared.DeclaringSyntaxReferences.Any(reference => reference.GetSyntax() is VariableDeclaratorSyntax);
}
