using Foundry.Application.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.TeamSpace;
using static Foundry.Application.Design.AlgorithmListViewModel;

namespace Foundry.UnitTest.Design;

/// <summary>The names of <c>disabledAlgorithms</c> that switch nothing off are reported, and only those (E1.12).</summary>
public sealed class ListAlgorithmsTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    [Fact]
    public void SwitchingOffAnAlgorithmATeamCanSwitchOffReportsNothing()
    {
        var listed = Listed([], "boundary.values");

        Assert.Empty(listed.Ignored);
    }

    [Fact]
    public void AnIdentifierIsNotReportedWhenOneOfItsVersionsCanBeSwitchedOff()
    {
        var secondVersion = new DeclaredAlgorithm(new Company(new AlgorithmReference("boundary.values", 2)), new AlgorithmSource("com.acme.Numbers"));

        var listed = Listed([secondVersion], "boundary.values");

        Assert.Empty(listed.Ignored);
    }

    [Fact]
    public void AnIdentifierOfAlgorithmsNoTechniqueSelectsIsReportedAsAlwaysOn()
    {
        var company = new DeclaredAlgorithm(new Company(new AlgorithmReference("com.acme.numbers", 1)), new AlgorithmSource("com.acme.Numbers"));

        var listed = Listed([company], "com.acme.numbers");

        Assert.Equal([new IgnoredSwitch("com.acme.numbers", IgnoredReason.AlwaysOn)], listed.Ignored);
    }

    private static AlgorithmListViewModel Listed(IEnumerable<DeclaredAlgorithm> added, string off)
    {
        var folder = new InMemoryTeamFolder();
        folder.SwitchOff(Payments, off);
        DeclaredAlgorithm[] core =
        [
            new(new BoundaryValuesV1(), new AlgorithmSource("core")),
            new(new EquivalencePartitionsV1(), new AlgorithmSource("core")),
        ];
        return new ListAlgorithmsUseCase(AlgorithmCatalog.Of([.. core, .. added]), new RetrieveDisabledAlgorithmsUseCase(folder))
            .Handle(new ListAlgorithmsQuery(Payments));
    }

    private sealed record Company(AlgorithmReference Reference) : IDesignAlgorithm
    {
        public IReadOnlyList<DesignedValue> Values(SchemaSpecification field) => [];
    }
}
