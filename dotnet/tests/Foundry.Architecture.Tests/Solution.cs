using ArchModel = ArchUnitNET.Domain.Architecture;
using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.Fluent.Conditions;
using ArchUnitNET.Loader;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Foundry.Architecture.Tests;

/// <summary>
/// The layers of Foundry as sets of types and the dependency rules between them, the same as the Java
/// ArchitectureTest: the domain depends on no other layer nor framework, the application on no adapter nor entry
/// point, the infrastructure on no entry point. The rules take their layers as parameters so that a
/// counter-example can run each of them on fixture types and prove it fails.
/// </summary>
internal static class Solution
{
    private static readonly System.Reflection.Assembly[] Assemblies =
    [
        typeof(Foundry.Domain.AssemblyMarker).Assembly,
        typeof(Foundry.Application.AssemblyMarker).Assembly,
        typeof(Foundry.Infrastructure.AssemblyMarker).Assembly,
        System.Reflection.Assembly.Load("Foundry.Host"),
        typeof(Foundry.Cli.Program).Assembly,
    ];

    /// <summary>Framework types, referenced without being loaded: matched by full name.</summary>
    public const string FrameworkTypes = @"^Microsoft\..*";

    public static readonly ArchModel Architecture = new ArchLoader().LoadAssemblies(Assemblies).Build();

    public static readonly ArchModel CounterExamples = new ArchLoader().LoadAssemblies(typeof(Solution).Assembly).Build();

    private static ConditionResult DependsOnNoFramework(IType type)
    {
        var framework = type.Dependencies.Select(dependency => dependency.Target.FullName)
            .FirstOrDefault(name => System.Text.RegularExpressions.Regex.IsMatch(name, FrameworkTypes));
        return new ConditionResult(type, framework is null, "depends on framework type " + framework);
    }

    public static IObjectProvider<IType> InAssembly(System.Reflection.Assembly assembly) =>
        Types().That().ResideInAssembly(assembly).As(assembly.GetName().Name!);

    public static IObjectProvider<IType> EntryPointAssemblies() =>
        Types().That().ResideInAssembly(Assemblies[3]).Or().ResideInAssembly(Assemblies[4]).As("entry points");

    public static IObjectProvider<IType> InNamespace(string pattern) =>
        Types().That().ResideInNamespaceMatching(pattern).As(pattern);

    /// <summary>Domain: no dependency on application, infrastructure, an entry point or a framework (Microsoft.*).</summary>
    public static IArchRule DomainDependsOnNoOuterLayerNorFramework(
        IObjectProvider<IType> domain, IObjectProvider<IType> outerLayers) =>
        Types().That().Are(domain).Should().NotDependOnAny(outerLayers).AndShould().FollowCustomCondition(DependsOnNoFramework, "not depend on a framework (Microsoft.*)")
            .Because("domain must not depend on an adapter, a use case, an entry point or a framework");

    /// <summary>Application: no dependency on an adapter or an entry point.</summary>
    public static IArchRule ApplicationDependsOnNoAdapterNorEntryPoint(
        IObjectProvider<IType> application, IObjectProvider<IType> adaptersAndEntryPoints) =>
        Types().That().Are(application).Should().NotDependOnAny(adaptersAndEntryPoints)
            .Because("use cases must not depend on an adapter or an entry point");

    /// <summary>Infrastructure: no dependency on an entry point.</summary>
    public static IArchRule InfrastructureDependsOnNoEntryPoint(
        IObjectProvider<IType> infrastructure, IObjectProvider<IType> entryPoints) =>
        Types().That().Are(infrastructure).Should().NotDependOnAny(entryPoints)
            .Because("infrastructure must not depend on an entry point");
}
