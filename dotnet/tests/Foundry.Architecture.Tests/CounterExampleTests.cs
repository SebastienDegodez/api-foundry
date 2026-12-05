using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Foundry.Architecture.Tests;

/// <summary>
/// Each rule of <see cref="ArchitectureTests"/> run on fixture types that break it: a rule that cannot fail proves
/// nothing.
/// </summary>
public sealed class CounterExampleTests
{
    private const string Fixtures = @"^Foundry\.Architecture\.Tests\.Fixtures\.";

    private static readonly IObjectProvider<IType> Domain = Solution.InNamespace(Fixtures + "Domain$");
    private static readonly IObjectProvider<IType> Application = Solution.InNamespace(Fixtures + "Application$");
    private static readonly IObjectProvider<IType> Infrastructure = Solution.InNamespace(Fixtures + "Infrastructure$");
    private static readonly IObjectProvider<IType> EntryPoints = Solution.InNamespace(Fixtures + "EntryPoint$");

    [Fact]
    public void Domain_rule_fails_on_a_domain_type_that_uses_an_application_type()
    {
        var outerLayers = Types().That().Are(Application).Or().Are(Infrastructure).Or().Are(EntryPoints).As("outer");

        var failures = Failures(Solution.DomainDependsOnNoOuterLayerNorFramework(Domain, outerLayers));

        Assert.Contains("DomainReachingApplication", failures);
    }

    [Fact]
    public void Domain_rule_fails_on_a_domain_type_that_uses_a_framework()
    {
        var outerLayers = Types().That().Are(Application).Or().Are(Infrastructure).Or().Are(EntryPoints).As("outer");

        var failures = Failures(Solution.DomainDependsOnNoOuterLayerNorFramework(Domain, outerLayers));
        Assert.Contains("DomainReachingFramework", failures);
    }

    [Fact]
    public void Application_rule_fails_on_a_use_case_that_uses_an_adapter()
    {
        var outer = Types().That().Are(Infrastructure).Or().Are(EntryPoints).As("outer");

        var failures = Failures(Solution.ApplicationDependsOnNoAdapterNorEntryPoint(Application, outer));

        Assert.Contains("ApplicationReachingInfrastructure", failures);
    }

    [Fact]
    public void Application_rule_fails_on_a_use_case_that_uses_an_entry_point()
    {
        var outer = Types().That().Are(Infrastructure).Or().Are(EntryPoints).As("outer");

        var failures = Failures(Solution.ApplicationDependsOnNoAdapterNorEntryPoint(Application, outer));

        Assert.Contains("ApplicationReachingEntryPoint", failures);
    }

    [Fact]
    public void Infrastructure_rule_fails_on_an_adapter_that_uses_an_entry_point()
    {
        var failures = Failures(Solution.InfrastructureDependsOnNoEntryPoint(Infrastructure, EntryPoints));

        Assert.Contains("InfrastructureReachingEntryPoint", failures);
    }

    private static string Failures(IArchRule rule) =>
        string.Join('\n', rule.Evaluate(Solution.CounterExamples).Where(result => !result.Passed).Select(result => result.Description));
}
