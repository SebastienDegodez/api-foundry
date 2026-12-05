using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.xUnitV3;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Foundry.Architecture.Tests;

public sealed class ArchitectureTests
{
    private static readonly IObjectProvider<IType> Domain = Solution.InAssembly(typeof(Foundry.Domain.AssemblyMarker).Assembly);
    private static readonly IObjectProvider<IType> Application = Solution.InAssembly(typeof(Foundry.Application.AssemblyMarker).Assembly);
    private static readonly IObjectProvider<IType> Infrastructure = Solution.InAssembly(typeof(Foundry.Infrastructure.AssemblyMarker).Assembly);
    private static readonly IObjectProvider<IType> EntryPoints = Solution.EntryPointAssemblies();

    [Fact]
    public void Domain_depends_on_no_other_layer_nor_framework()
    {
        var outerLayers = Types().That().Are(Application).Or().Are(Infrastructure).Or().Are(EntryPoints).As("outer layers");

        Solution.DomainDependsOnNoOuterLayerNorFramework(Domain, outerLayers).Check(Solution.Architecture);
    }

    [Fact]
    public void Application_depends_on_no_adapter_nor_entry_point()
    {
        var adaptersAndEntryPoints = Types().That().Are(Infrastructure).Or().Are(EntryPoints).As("adapters and entry points");

        Solution.ApplicationDependsOnNoAdapterNorEntryPoint(Application, adaptersAndEntryPoints)
            .Check(Solution.Architecture);
    }

    [Fact]
    public void Infrastructure_depends_on_no_entry_point()
    {
        Solution.InfrastructureDependsOnNoEntryPoint(Infrastructure, EntryPoints).Check(Solution.Architecture);
    }

    [Fact]
    public void The_layers_are_not_empty_so_that_the_rules_prove_something()
    {
        Assert.NotEmpty(Domain.GetObjects(Solution.Architecture));
        Assert.NotEmpty(Application.GetObjects(Solution.Architecture));
        Assert.NotEmpty(Infrastructure.GetObjects(Solution.Architecture));
        Assert.NotEmpty(EntryPoints.GetObjects(Solution.Architecture));
    }
}
