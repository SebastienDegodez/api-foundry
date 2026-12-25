using Foundry.Application.Design.Published;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.TeamContext;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>The git lookup of a contract: one read of the declared path on main, none for another path (E1.9, E2.4).</summary>
public sealed class TeamContractAtTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private const string Repository = "payments/order-api";
    private const string Target = "contracts/order.yaml";

    [Fact]
    public async Task The_git_lookup_reads_only_the_declared_path_and_finds_it_past_an_unrelated_file()
    {
        var reads = new List<string>();
        var sources = Reads(location =>
        {
            reads.Add(location.Path.Value);
            return location.Path.Value == Target
                ? new ContractDocument(Target, "openapi: 3.0.3\n")
                : throw new InvalidOperationException($"{location.Path.Value} is not the contract looked up");
        });

        var found = await TeamContracts.AtAsync(Payments, sources, Bound(), Target, TestContext.Current.CancellationToken);

        Assert.Equal(new RepositoryContract("openapi: 3.0.3\n", new RepositoryName(Forge.GitHub, Repository)), found);
        Assert.Equal([Target], reads);
    }

    [Fact]
    public async Task A_path_the_team_pattern_does_not_match_is_not_read()
    {
        var reads = new List<string>();

        var found = await TeamContracts.AtAsync(
            Payments, Reads(location => { reads.Add(location.Path.Value); return null; }), Bound(), "docs/readme.md", TestContext.Current.CancellationToken);

        Assert.Null(found);
        Assert.Empty(reads);
    }

    [Fact]
    public async Task A_repository_that_does_not_answer_gives_no_contract()
    {
        var found = await TeamContracts.AtAsync(
            Payments,
            Reads(_ => throw new RepositoryUnavailableException(Forge.GitHub)),
            Bound(),
            Target,
            TestContext.Current.CancellationToken);

        Assert.Null(found);
    }

    private static TeamContractAsyncReads Reads(Func<ContractLocation, ContractDocument?> contractAt) => new(
        _ => throw new InvalidOperationException("the imported APIs are not read by a git lookup"),
        (_, _) => throw new InvalidOperationException("Microcks is not read by a git lookup"),
        (_, _) => ValueTask.FromResult<DeclaredContractFiles?>(
            new DeclaredContractFiles(new RepositoryName(Forge.GitHub, Repository), new ContractFilePattern("contracts/*.yaml"))),
        (_, _) => throw new InvalidOperationException("the file list is not read by a git lookup"),
        (_, _) => throw new InvalidOperationException("the owner is not read by a git lookup"),
        (location, _) => ValueTask.FromResult(contractAt(location)));

    private static Func<TeamSpaceId, RepositoryName, CancellationToken, ValueTask<bool>> Bound() =>
        async (teamSpaceId, repository, token) => (await AdminBindings.Bindings(_ =>
            new BoundRepositories([new RepositoryScope(Forge.GitHub, Repository)])).RepositoriesOfAsync(teamSpaceId, token)).Covers(repository);
}
