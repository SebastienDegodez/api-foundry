using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;

namespace Foundry.UnitTest.ProposalAdapters;

using AutomaticMerge = Foundry.Domain.Proposal.AutomaticMerge;

/// <summary>The files of the automatic merges when one of them is not what Foundry wrote: it is told, and keeps no other merge from its retry.</summary>
public sealed class FileAutomaticMergesTests : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-merges-").FullName;
    private readonly List<string> skipped = [];

    [Theory]
    [InlineData("not json")]
    [InlineData("null", 0)]
    [InlineData("""{"proposal":"p-1","teamSpace":"payments-team"}""")]
    [InlineData(null, 1, "\"state\":\"Awaiting\"", "\"state\":\"99999999999\"")]
    [InlineData(null, 1, "\"state\":\"Awaiting\"", "\"state\":\"7\"")]
    [InlineData(null, 1, "\"forge\":\"github\"", "\"forge\":\"elsewhere\"")]
    [InlineData(null, 1, "\"repository\":\"payments/order-api\"", "\"repository\":\"order-api\"")]
    [InlineData(null, 1, "\"since\":\"2027", "\"since\":\"the year 2027")]
    public async Task A_document_that_is_no_merge_is_skipped_and_told(string? document, int told = 1, string former = "", string changed = "")
    {
        var token = TestContext.Current.CancellationToken;
        var merges = new FileAutomaticMerges(folder, skipped.Add);
        await merges.SaveAsync(Merge("p-1"), token);
        var file = Assert.Single(Directory.GetFiles(Merges));
        var written = await File.ReadAllTextAsync(file, token);
        Assert.Contains(former, written, StringComparison.Ordinal);
        await File.WriteAllTextAsync(file, document ?? written.Replace(former, changed, StringComparison.Ordinal), token);
        await merges.SaveAsync(Merge("p-2"), token);

        Assert.Equal(["p-2"], (await merges.AwaitingAsync(token)).Select(merge => merge.ProposalId().Value));
        Assert.Equal(told, skipped.Count);
    }

    [Fact]
    public async Task A_linked_folder_is_neither_read_nor_written()
    {
        var token = TestContext.Current.CancellationToken;
        var elsewhere = Path.Combine(folder, "elsewhere");
        await new FileAutomaticMerges(elsewhere).SaveAsync(Merge("p-1"), token);
        var store = Path.Combine(folder, "store");
        Directory.CreateDirectory(Path.Combine(store, Payments.Value));
        Directory.CreateSymbolicLink(Path.Combine(store, Payments.Value, "automatic-merges"), Path.Combine(elsewhere, Payments.Value, "automatic-merges"));
        var merges = new FileAutomaticMerges(store, skipped.Add);

        Assert.Empty(await merges.AwaitingAsync(token));
        Assert.Null(await merges.FindAsync(new ProposalId("p-1"), Payments, token));
        await Assert.ThrowsAsync<IOException>(async () => await merges.SaveAsync(Merge("p-2"), token));
        await merges.ForgetAsync(Merge("p-1"), token);
        Assert.Single(await new FileAutomaticMerges(elsewhere).AwaitingAsync(token));
    }

    public void Dispose() => Directory.Delete(folder, recursive: true);

    private string Merges => Path.Combine(folder, Payments.Value, "automatic-merges");

    private static AutomaticMerge Merge(string proposal) => AutomaticMerge.Awaiting(new ProposalId(proposal), Payments,
        new PullRequestLocation(new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "main"), new BranchName("foundry/7f3a9c2e")),
            new Uri("https://github.com/payments/order-api/pull/7"), new PullRequestPin("7", new MergeCommit("a1b2c3d"))),
        new DateTimeOffset(2027, 1, 6, 12, 0, 0, TimeSpan.Zero));
}
