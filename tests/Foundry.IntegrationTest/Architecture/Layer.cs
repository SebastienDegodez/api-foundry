using System.Reflection;
using NetArchTest.Rules;

namespace Foundry.IntegrationTest.Architecture;

/// <summary>
/// A set of types the rules scan: the types of an assembly under a namespace. The real layers are loaded through the
/// marker interface of their assembly, never by name; the counter-examples are the fixture namespaces of this assembly.
/// </summary>
public sealed record Layer(Assembly Assembly, string Namespace)
{
    public static Layer Domain { get; } = new(typeof(Foundry.Domain.IDomainMarker).Assembly, "Foundry.Domain");

    public static Layer Application { get; } = new(typeof(Foundry.Application.IApplicationMarker).Assembly, "Foundry.Application");

    public static Layer Infrastructure { get; } = new(typeof(Foundry.Infrastructure.IInfrastructureMarker).Assembly, "Foundry.Infrastructure");

    /// <summary>The support code the adapters and the entry points share: no port, no adapter.</summary>
    public static Layer Toolkit { get; } = new(typeof(Foundry.Toolkit.IToolkitMarker).Assembly, "Foundry.Toolkit");

    public static Layer Api { get; } = new(typeof(Foundry.Api.IApiMarker).Assembly, "Foundry.Api");

    public static Layer Cli { get; } = new(typeof(Foundry.Cli.ICliMarker).Assembly, "Foundry.Cli");

    /// <summary>The layers that sit outside the core: the adapters, the entry points and the support code they share.</summary>
    public static string[] OuterNamespaces { get; } = [Infrastructure.Namespace, Toolkit.Namespace, Api.Namespace, Cli.Namespace];

    /// <summary>Every type of the layer but the compiler's own (named <c>&lt;…&gt;</c>).</summary>
    public PredicateList Types() => NetArchTest.Rules.Types.InAssembly(Assembly)
        .That().DoNotHaveNameStartingWith("<").And().ResideInNamespace(Namespace);

    /// <summary>The same types, tools' namespaces (Coverlet, Stryker.NET) out: they hold no business code.</summary>
    public PredicateList BusinessTypes() => Tools().Aggregate(Types(), (types, tool) => types.And().DoNotResideInNamespace(tool));

    /// <summary>The namespaces Coverlet and Stryker.NET add to the assembly: scanned for none, allowed to all.</summary>
    public string[] Tools() => Assembly.GetTypes()
        .Select(type => type.Namespace)
        .OfType<string>()
        .Where(name => name.StartsWith("Coverlet.Core.Instrumentation", StringComparison.Ordinal)
            || name.StartsWith("Stryker", StringComparison.Ordinal))
        .Distinct()
        .ToArray();

    /// <summary>
    /// The types the compiler names <c>&lt;…&gt;</c> (<c>&lt;&gt;z__ReadOnlyArray`1</c> for a collection expression, a
    /// <c>file</c> class): out of the scan by their name, allowed to all by their full name, never by their namespace,
    /// which is the business one.
    /// </summary>
    public string[] Generated() => Assembly.GetTypes()
        .Where(type => type.DeclaringType is null && type.Name.StartsWith('<'))
        .Select(type => type.FullName!)
        .ToArray();
}
