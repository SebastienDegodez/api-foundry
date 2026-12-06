using Microsoft.CodeAnalysis;

namespace Foundry.Analyzers;

/// <summary>The diagnostics of the Object Calisthenics rules the domain follows.</summary>
internal static class Descriptors
{
    private const string Category = "ObjectCalisthenics";

    public static readonly DiagnosticDescriptor TooManyFields = new(
        "FA001",
        "A class holds at most two instance fields",
        "'{0}' holds {1} instance fields; at most 2 are allowed, extract a class for the others",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor NoElse = new(
        "FA002",
        "No else keyword",
        "Do not use 'else': return early, use a guard clause or polymorphism",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor NestedIndentation = new(
        "FA003",
        "One level of indentation per method",
        "'{0}' nests a control statement inside another one; extract the inner block into a method",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);
}
