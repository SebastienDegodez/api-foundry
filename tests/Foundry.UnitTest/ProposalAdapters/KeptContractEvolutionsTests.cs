using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Stores;
using Microsoft.Data.Sqlite;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>The kept evolutions when one is not what Foundry wrote: it is told, and hides no other.</summary>
public sealed class KeptContractEvolutionsTests : IDisposable
{
    private static readonly ApiName Payments = new("acme-payments");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-evolutions-").FullName;
    private readonly List<string> skipped = [];

    [Theory]
    [InlineData("not json", 1)]
    [InlineData("null", 0)]
    [InlineData("""{"id":"a1"}""", 1)]
    [InlineData(null, 1, "\"proposedAt\":\"2027", "\"proposedAt\":\"the year 2027")]
    [InlineData(null, 1, "\"lines\":[\"-b\"]", "\"lines\":[\"b\"]")]
    [InlineData(null, 1, "\"lines\":[\"-b\"]", "\"lines\":[\"\"]")]
    [InlineData(null, 1, "\"reason\":\"why\"", "\"reason\":null")]
    [InlineData(null, 1, "\"line\":1,", "")]
    [InlineData(null, 1, "\"changes\":[", "\"changes\":[null,")]
    [InlineData(null, 1, "\"teamSpace\":\"checkout-team\"", "\"teamSpace\":\"No Team\"")]
    public async Task A_file_that_is_no_evolution_is_skipped_and_told(string? document, int told, string former = "", string changed = "")
    {
        var token = TestContext.Current.CancellationToken;
        var evolutions = new FileContractEvolutions(folder, skipped.Add);
        await evolutions.AddAsync(Evolution("a1"), token);
        var file = Assert.Single(Directory.GetFiles(folder, "*.json", SearchOption.AllDirectories));
        var written = await File.ReadAllTextAsync(file, token);
        Assert.Contains(former, written, StringComparison.Ordinal);
        await File.WriteAllTextAsync(file, document ?? written.Replace(former, changed, StringComparison.Ordinal), token);
        await evolutions.AddAsync(Evolution("a2"), token);

        Assert.Equal(["a2"], (await evolutions.AboutAsync([Payments], token)).Select(evolution => evolution.Id.Value));
        Assert.Equal(told, skipped.Count);
    }

    [Fact]
    public async Task A_row_that_is_no_evolution_is_skipped_and_told()
    {
        var token = TestContext.Current.CancellationToken;
        var database = SqliteSchema.AppliedIn(folder);
        SqliteSchema.Execute(database, "INSERT INTO contract_evolutions (api, id, team_space, document) VALUES ('acme-payments', 'a1', 'checkout-team', '{ not json')");
        var evolutions = new DatabaseContractEvolutions(new SqliteStateDatabase(database), skipped.Add);
        await evolutions.AddAsync(Evolution("a2"), token);

        Assert.Equal(["a2"], (await evolutions.AboutAsync([Payments], token)).Select(evolution => evolution.Id.Value));
        Assert.Single(skipped);
    }

    [Theory]
    [InlineData("\"decidedAt\":\"2027", "\"decidedAt\":\"the year 2027")]
    [InlineData("\"reviewer\":\"ines\"", "\"reviewer\":null")]
    [InlineData(",\"reason\":\"budget\"", "")]
    public async Task A_decision_that_is_none_is_skipped_and_told(string former, string changed)
    {
        var token = TestContext.Current.CancellationToken;
        var evolutions = new FileContractEvolutions(folder, skipped.Add);
        await evolutions.AddAsync(Evolution("a1"), token);
        var evolution = Assert.Single(await evolutions.AboutAsync([Payments], token));
        evolution.Reject(new DecidingTeam(new TeamSpaceId("payments-team"), new DecisionStamp(new Reviewer("ines"), DateTimeOffset.UnixEpoch.AddYears(57))), new DecisionReason("budget"));
        await evolutions.SaveAsync(evolution, token);
        var file = Assert.Single(Directory.GetFiles(folder, "*.json", SearchOption.AllDirectories));
        var written = await File.ReadAllTextAsync(file, token);
        Assert.Contains(former, written, StringComparison.Ordinal);
        await File.WriteAllTextAsync(file, written.Replace(former, changed, StringComparison.Ordinal), token);

        Assert.Empty(await evolutions.AboutAsync([Payments], token));
        Assert.Single(skipped);
    }

    [Fact]
    public async Task A_linked_file_is_not_written()
    {
        var token = TestContext.Current.CancellationToken;
        var evolutions = new FileContractEvolutions(folder, skipped.Add);
        await evolutions.AddAsync(Evolution("a1"), token);
        var evolution = Assert.Single(await evolutions.AboutAsync([Payments], token));
        evolution.Reject(new DecidingTeam(new TeamSpaceId("payments-team"), new DecisionStamp(new Reviewer("ines"), DateTimeOffset.UnixEpoch)), DecisionReason.None());
        var file = Assert.Single(Directory.GetFiles(folder, "*.json", SearchOption.AllDirectories));
        var elsewhere = Path.Combine(folder, "elsewhere.json");
        File.Move(file, elsewhere);
        File.CreateSymbolicLink(file, elsewhere);

        await Assert.ThrowsAsync<IOException>(() => evolutions.SaveAsync(evolution, token));
        Assert.DoesNotContain("reviewer", await File.ReadAllTextAsync(elsewhere, token), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_linked_folder_is_neither_read_nor_written()
    {
        var token = TestContext.Current.CancellationToken;
        var elsewhere = Path.Combine(folder, "elsewhere");
        await new FileContractEvolutions(elsewhere).AddAsync(Evolution("a1"), token);
        var linked = Assert.Single(Directory.GetDirectories(Path.Combine(elsewhere, ".contract-evolutions")));
        var store = Path.Combine(folder, "store");
        Directory.CreateDirectory(Path.Combine(store, ".contract-evolutions"));
        Directory.CreateSymbolicLink(Path.Combine(store, ".contract-evolutions", Path.GetFileName(linked)), linked);
        var evolutions = new FileContractEvolutions(store, skipped.Add);

        await Assert.ThrowsAsync<IOException>(() => evolutions.AboutAsync([Payments], token));
        await Assert.ThrowsAsync<IOException>(() => evolutions.AddAsync(Evolution("a2"), token));
        Assert.Single(Directory.GetFiles(linked));
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private static ContractEvolution Evolution(string id) => ContractEvolution.Propose(new EvolutionId(id),
        new FiledEvolution(new EvolutionAuthor(new TeamSpaceId("checkout-team"), new ProposingAgent("Karim", "claude-code")), DateTimeOffset.UnixEpoch.AddYears(57)),
        new EvolutionSubject(ApiIdentity.Of(Payments.Value, "2.3.0"), new EvolutionRationale("why", [new EvolutionChange(new ContractEdit("b", "c"), new ChangedPassage(1, new LineDifferences([new(LineChange.Removed, "b")])))])));
}
