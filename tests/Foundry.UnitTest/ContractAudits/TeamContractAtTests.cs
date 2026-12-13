using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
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
    public void The_git_lookup_reads_only_the_declared_path_and_finds_it_past_an_unrelated_file()
    {
        var reads = new List<string>();
        var sources = Reads(location =>
        {
            reads.Add(location.Path.Value);
            return location.Path.Value == Target
                ? new ContractDocument(Target, "openapi: 3.0.3\n")
                : throw new InvalidOperationException($"{location.Path.Value} is not the contract looked up");
        });

        var found = TeamContracts.At(Payments, sources, Declaration(), Target);

        Assert.Equal(new RepositoryContract("openapi: 3.0.3\n", new RepositoryName(Forge.GitHub, Repository)), found);
        Assert.Equal([Target], reads);
    }

    [Fact]
    public void A_path_the_team_pattern_does_not_match_is_not_read()
    {
        var reads = new List<string>();

        var found = TeamContracts.At(Payments, Reads(location => { reads.Add(location.Path.Value); return null; }), Declaration(), "docs/readme.md");

        Assert.Null(found);
        Assert.Empty(reads);
    }

    [Fact]
    public void A_repository_that_does_not_answer_gives_no_contract()
    {
        var found = TeamContracts.At(
            Payments,
            Reads(_ => throw new RepositoryUnavailableException(Forge.GitHub)),
            Declaration(),
            Target);

        Assert.Null(found);
    }

    private static TeamContractReads Reads(Func<ContractLocation, ContractDocument?> contractAt) => new(
        () => throw new InvalidOperationException("the imported APIs are not read by a git lookup"),
        _ => throw new InvalidOperationException("Microcks is not read by a git lookup"),
        _ => new DeclaredContractFiles(new RepositoryName(Forge.GitHub, Repository), new ContractFilePattern("contracts/*.yaml")),
        _ => throw new InvalidOperationException("the file list is not read by a git lookup"),
        _ => throw new InvalidOperationException("the owner is not read by a git lookup"),
        contractAt);

    private static RepositoryDeclaration Declaration() => new(AdminBindings.Bindings(_ =>
        new BoundRepositories([new RepositoryScope(Forge.GitHub, Repository)])));
}
