using Foundry.Application.Design;
using Foundry.Infrastructure.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.TeamSpace;
using static Foundry.Application.Design.AlgorithmListViewModel;
using Foundry.Application.TeamSpace;

namespace Foundry.UnitTest.Design;

/// <summary>The names of <c>disabledAlgorithms</c> that switch nothing off are reported, and only those (E1.12).</summary>
public sealed class ListAlgorithmsTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    [Fact]
    public async Task SwitchingOffAnAlgorithmATeamCanSwitchOffReportsNothing()
    {
        var listed = await Listed([], "boundary.values");

        Assert.Empty(listed.Ignored);
    }

    [Fact]
    public async Task AnIdentifierIsNotReportedWhenOneOfItsVersionsCanBeSwitchedOff()
    {
        var secondVersion = new DeclaredAlgorithm(new Company(new AlgorithmReference("boundary.values", 2)), new AlgorithmSource("com.acme.Numbers"));

        var listed = await Listed([secondVersion], "boundary.values");

        Assert.Empty(listed.Ignored);
    }

    private static async Task<AlgorithmListViewModel> Listed(IEnumerable<DeclaredAlgorithm> added, string off)
    {
        var folder = new InMemoryTeamFolder();
        folder.SwitchOff(Payments, off);
        DeclaredAlgorithm[] core =
        [
            new(new BoundaryValuesV1(), new AlgorithmSource("core")),
            new(new EquivalencePartitionsV1(), new AlgorithmSource("core")),
        ];
        return await new ListAlgorithmsUseCase(AlgorithmCatalog.Of([.. core, .. added]), new TeamDisabledAlgorithms(new TeamSpaceSettings(folder, new NoTeamAiChoices())), Contributor.OfTheTeam)
            .HandleAsync(new ListAlgorithmsQuery(Payments), TestContext.Current.CancellationToken);
    }

    private sealed record Company(AlgorithmReference Reference) : IDesignAlgorithm
    {
        public IReadOnlyList<DesignedValue> Values(SchemaSpecification field) => [];
    }
}
