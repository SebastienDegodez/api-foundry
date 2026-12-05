using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Foundry.Analyzers;

/// <summary>FA001: a class, record or struct holds at most two instance fields (auto-property backing fields count).</summary>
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

        return type.GetMembers().OfType<IFieldSymbol>().Count(field => !field.IsStatic && !field.IsConst);
    }
}
