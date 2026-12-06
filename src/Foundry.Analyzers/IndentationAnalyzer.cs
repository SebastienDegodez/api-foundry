using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Foundry.Analyzers;

/// <summary>
/// FA003: a control statement (if, loop, switch, try, using, lock) holds no other control statement,
/// so a method has one level of indentation beyond its own body. A lambda is part of the body that holds it:
/// the control statements of its block count with those around it. A local function is a body of its own.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class IndentationAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        ImmutableArray.Create(Descriptors.NestedIndentation);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.IfStatement, SyntaxKind.ForStatement,
            SyntaxKind.ForEachStatement, SyntaxKind.WhileStatement, SyntaxKind.DoStatement, SyntaxKind.SwitchStatement,
            SyntaxKind.TryStatement, SyntaxKind.UsingStatement, SyntaxKind.LockStatement);
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        var statement = (StatementSyntax)context.Node;
        if (IsElseIf(statement) || !HasOuterControl(statement))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            Descriptors.NestedIndentation, statement.GetFirstToken().GetLocation(), MemberName(statement)));
    }

    private static bool IsElseIf(StatementSyntax statement) => statement.Parent is ElseClauseSyntax;

    private static bool HasOuterControl(StatementSyntax statement)
    {
        foreach (var ancestor in statement.Ancestors())
        {
            if (IsBodyBoundary(ancestor))
            {
                return false;
            }

            if (IsControl(ancestor))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsBodyBoundary(SyntaxNode node) =>
        node is BaseMethodDeclarationSyntax or AccessorDeclarationSyntax or LocalFunctionStatementSyntax;

    private static bool IsControl(SyntaxNode node) =>
        node is IfStatementSyntax or ForStatementSyntax or ForEachStatementSyntax or WhileStatementSyntax
            or DoStatementSyntax or SwitchStatementSyntax or TryStatementSyntax or UsingStatementSyntax
            or LockStatementSyntax;

    private static string MemberName(SyntaxNode node) =>
        node.Ancestors().OfType<BaseMethodDeclarationSyntax>().FirstOrDefault() is MethodDeclarationSyntax method
            ? method.Identifier.Text
            : "member";
}
