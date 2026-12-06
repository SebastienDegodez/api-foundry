using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Foundry.Analyzers;

/// <summary>FA002: no else clause.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NoElseAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        ImmutableArray.Create(Descriptors.NoElse);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.ElseClause);
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        var clause = (ElseClauseSyntax)context.Node;
        context.ReportDiagnostic(Diagnostic.Create(Descriptors.NoElse, clause.ElseKeyword.GetLocation()));
    }
}
