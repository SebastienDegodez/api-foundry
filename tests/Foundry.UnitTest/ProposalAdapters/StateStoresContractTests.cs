using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.Authorization;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Aggregate = Foundry.Domain.Proposal.Proposal;

namespace Foundry.UnitTest.ProposalAdapters;

using AutomaticMerge = Foundry.Domain.Proposal.AutomaticMerge;

/// <summary>
/// One suite of the state of Proposal and decision, played against each adapter an instance may choose (#617, AC-04; #618,
/// AC-05): the files of <c>foundry.decisions.directory</c> and the SQLite database whose schema the chart's schema project
/// gives, here (StateStoresTests.cs), and the PostgreSQL database, in Foundry.IntegrationTest once it links this file (D8). Each
/// adapter is built as a start of Foundry builds it, from <c>foundry.storage.mode</c> (<see cref="StateStorageModule"/>).
/// </summary>
public abstract class StateStoresContractTests : IDisposable
{
    private static readonly DateTimeOffset Noon = DateTimeOffset.Parse("2027-01-06T12:00:00Z", CultureInfo.InvariantCulture);
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");

    private readonly MovingClock clock = new(Noon);

    protected string Folder { get; } = Directory.CreateTempSubdirectory("foundry-state-stores-").FullName;

    /// <summary>The settings of a start in this suite's mode.</summary>
    protected abstract Dictionary<string, string?> Settings();

    [Fact]
    public async Task A_proposal_is_found_again_by_its_team_space_only()
    {
        var stores = Start();
        await stores.Proposals.SaveAsync(Proposal("p-1", Payments), TestContext.Current.CancellationToken);

        var again = Start();

        Assert.NotNull(await again.Proposals.FindAsync(new ProposalId("p-1"), Payments, TestContext.Current.CancellationToken));
        Assert.Null(await again.Proposals.FindAsync(new ProposalId("p-1"), Claims, TestContext.Current.CancellationToken));
        Assert.Empty(await again.Proposals.AllInAsync(Claims, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Proposals_are_listed_in_the_order_of_their_first_submission_kept_when_saved_again()
    {
        var stores = Start();
        await SubmitAt(stores, "late", Noon.AddMinutes(30));
        await SubmitAt(stores, "early", Noon);
        clock.Set(Noon.AddHours(2));
        await stores.Proposals.SaveAsync((await stores.Proposals.FindAsync(new ProposalId("late"), Payments, TestContext.Current.CancellationToken))!, TestContext.Current.CancellationToken);
        await SubmitAt(stores, "latest", Noon.AddHours(1));

        Assert.Equal(["early", "late", "latest"], await IdsIn(Start(), Payments));
    }

    [Fact]
    public async Task A_proposal_forgotten_since_it_was_loaded_is_not_saved_again()
    {
        var stores = Start();
        await SubmitAt(stores, "p-1", Noon);
        var loaded = await stores.Proposals.FindAsync(new ProposalId("p-1"), Payments, TestContext.Current.CancellationToken);
        Assert.NotNull(loaded);
        await stores.Kept.ForgetSubmittedBeforeAsync(Payments, Noon.AddSeconds(1), TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<ProposalChangedMeanwhileException>(async () => await stores.Proposals.SaveAsync(loaded, TestContext.Current.CancellationToken));
        Assert.Null(await stores.Proposals.FindAsync(new ProposalId("p-1"), Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Forgetting_removes_the_proposals_of_that_team_space_submitted_strictly_before_and_keeps_the_others()
    {
        var stores = Start();
        await SubmitAt(stores, "before", Noon.AddSeconds(-1));
        await SubmitAt(stores, "at", Noon);
        await SubmitAt(stores, "claims-before", Noon.AddDays(-1), Claims);

        await stores.Kept.ForgetSubmittedBeforeAsync(Payments, Noon, TestContext.Current.CancellationToken);

        Assert.Equal(["at"], await IdsIn(stores, Payments));
        Assert.Equal(["claims-before"], await IdsIn(stores, Claims));
        Assert.Equal([Claims, Payments], await stores.Kept.TeamSpacesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_proposal_removed_is_gone_for_every_replica_and_the_others_stay()
    {
        var token = TestContext.Current.CancellationToken;
        var stores = Start();
        await SubmitAt(stores, "removed", Noon);
        await SubmitAt(stores, "kept", Noon.AddMinutes(1));
        await SubmitAt(stores, "removed", Noon, Claims);

        await stores.Proposals.RemoveAsync(new ProposalId("removed"), Payments, token);
        await stores.Proposals.RemoveAsync(new ProposalId("removed"), Payments, token);
        await stores.Proposals.RemoveAsync(new ProposalId("never submitted"), Payments, token);

        Assert.Equal(["kept"], await IdsIn(Start(), Payments));
        Assert.Equal(["removed"], await IdsIn(Start(), Claims));
    }

    [Fact]
    public async Task A_new_proposed_contract_never_overwrites_the_one_kept_under_its_id()
    {
        var stores = Start();
        await stores.ProposedContracts.SaveAsync(ProposedContract("payment-webhooks", Noon), TestContext.Current.CancellationToken);

        await stores.ProposedContracts.SaveAsync(ProposedContract("payment-webhooks", Noon.AddDays(1)), TestContext.Current.CancellationToken);

        var kept = Assert.Single(await stores.ProposedContracts.AllInAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(Noon, (await ViewOf(kept)).ProposedAt);
    }

    [Fact]
    public async Task A_proposed_contract_decided_by_another_request_since_it_was_found_is_refused()
    {
        var stores = Start();
        var proposed = ProposedContract("payment-webhooks", Noon);
        await stores.ProposedContracts.SaveAsync(proposed, TestContext.Current.CancellationToken);
        var id = new ProposedContractId(IdOf("payment-webhooks"));
        var first = await stores.ProposedContracts.FindAsync(id, Payments, TestContext.Current.CancellationToken);
        Assert.NotNull(first);
        var second = await Start().ProposedContracts.FindAsync(id, Payments, TestContext.Current.CancellationToken);
        Assert.NotNull(second);
        first.Accept(new DecisionStamp(new Reviewer("Inès"), Noon));
        await stores.ProposedContracts.SaveAsync(first, TestContext.Current.CancellationToken);

        second.Reject(new DecisionReason("legacy"), new DecisionStamp(new Reviewer("Malik"), Noon));

        await Assert.ThrowsAsync<ProposalChangedMeanwhileException>(async () => await stores.ProposedContracts.SaveAsync(second, TestContext.Current.CancellationToken));
        Assert.Equal(("Inès", Decision.Accepted), ((await ViewOf((await Start().ProposedContracts.FindAsync(id, Payments, TestContext.Current.CancellationToken))!)).DecidedBy, (await ViewOf((await stores.ProposedContracts.FindAsync(id, Payments, TestContext.Current.CancellationToken))!)).State));
    }

    [Fact]
    public async Task Proposed_contracts_are_listed_by_id_for_their_team_space_only_and_name_their_team_spaces()
    {
        var stores = Start();
        await stores.ProposedContracts.SaveAsync(ProposedContract("legacy-batch", Noon), TestContext.Current.CancellationToken);
        await stores.ProposedContracts.SaveAsync(ProposedContract("payment-webhooks", Noon), TestContext.Current.CancellationToken);
        await stores.ProposedContracts.SaveAsync(ProposedContract("claims-feed", Noon, Claims), TestContext.Current.CancellationToken);

        List<string> listed = [];
        foreach (var contract in await Start().ProposedContracts.AllInAsync(Payments, TestContext.Current.CancellationToken))
        {
            listed.Add((await ViewOf(contract)).Id);
        }

        Assert.Equal(new[] { IdOf("legacy-batch"), IdOf("payment-webhooks") }.Order(StringComparer.Ordinal), listed);
        Assert.Null(await stores.ProposedContracts.FindAsync(new ProposedContractId(IdOf("claims-feed")), Payments, TestContext.Current.CancellationToken));
        Assert.Equal([Claims, Payments], await stores.Spaces.TeamSpacesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_team_spaces_holding_proposed_contracts_are_named_asynchronously_in_the_same_order()
    {
        var stores = Start();
        Assert.Empty(await stores.Spaces.TeamSpacesAsync(TestContext.Current.CancellationToken));
        await stores.ProposedContracts.SaveAsync(ProposedContract("payment-webhooks", Noon), TestContext.Current.CancellationToken);
        await stores.ProposedContracts.SaveAsync(ProposedContract("claims-feed", Noon, Claims), TestContext.Current.CancellationToken);

        Assert.Equal([Claims, Payments], await Start().Spaces.TeamSpacesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task An_id_that_is_no_digest_names_no_proposed_contract_and_is_never_kept()
    {
        var stores = Start();

        Assert.Null(await stores.ProposedContracts.FindAsync(new ProposedContractId("../payments"), Payments, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentException>(async () => await stores.ProposedContracts.SaveAsync(Domain.Proposal.ProposedContract.Propose(new ProposedContractId("../payments"), Payments,
            Content("payment-webhooks"), Noon), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_proposal_or_a_proposed_contract_longer_than_the_store_keeps_is_refused_and_not_kept()
    {
        var stores = Start();
        var examples = new string('x', FileProposalStore.MaximumDocumentBytes);
        var tooLong = Aggregate.Submit(new ProposalId("too-long"), Payments,
            new ProposedContent(new ProposalSubject(ApiIdentity.Of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")),
                new ProposedFiles([new ProposedFile("examples/api-pastry-2.0.examples.yaml", examples)]), new CoverageReport([])),
            [ReviewItem.Pending(new ReviewItemKey(new OperationKey("GET /pastry"), new ItemName("nominal")), new Provenance("nominal"))], [], []);
        var document = "openapi: 3.0.3\ninfo: {title: " + examples + ", version: 1.0.0}\n";
        var longContract = Domain.Proposal.ProposedContract.Propose(
            new ProposedContractId(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(document)))), Payments,
            new ProposedContractContent(new ProposedFlow(new TrafficFlowName("payment-webhooks"), new ItemName("payment-webhooks.openapi.yaml")),
                new ContractStructure(new ProposedOperations([]), new DocumentText(document))), Noon);

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await stores.Proposals.SaveAsync(tooLong, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await stores.ProposedContracts.SaveAsync(longContract, TestContext.Current.CancellationToken));
        Assert.Empty(await Start().Proposals.AllInAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Empty(await Start().ProposedContracts.AllInAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_proposal_saved_asynchronously_is_found_again_by_its_team_space_only_in_the_order_of_its_first_submission()
    {
        var token = TestContext.Current.CancellationToken;
        var stores = Start();
        clock.Set(Noon.AddMinutes(30));
        await stores.Proposals.SaveAsync(Proposal("late", Payments), token);
        clock.Set(Noon);
        await stores.Proposals.SaveAsync(Proposal("early", Payments), token);
        clock.Set(Noon.AddHours(2));
        await stores.Proposals.SaveAsync((await stores.Proposals.FindAsync(new ProposalId("late"), Payments, token))!, token);

        var again = Start();

        Assert.NotNull(await again.Proposals.FindAsync(new ProposalId("late"), Payments, token));
        Assert.Null(await again.Proposals.FindAsync(new ProposalId("late"), Claims, token));
        Assert.Empty(await again.Proposals.AllInAsync(Claims, token));
        List<string> stored = [];
        foreach (var proposal in await again.Proposals.AllInAsync(Payments, token))
        {
            stored.Add(await StoredProposalOf(proposal));
        }

        Assert.Equal(["early", "late"], stored);
        Assert.Equal(["early", "late"], await IdsIn(again, Payments));
    }

    [Fact]
    public async Task A_proposal_forgotten_since_it_was_loaded_is_not_saved_again_asynchronously()
    {
        var token = TestContext.Current.CancellationToken;
        var stores = Start();
        await SubmitAt(stores, "p-1", Noon);
        var loaded = await stores.Proposals.FindAsync(new ProposalId("p-1"), Payments, token);
        Assert.NotNull(loaded);
        await stores.Kept.ForgetSubmittedBeforeAsync(Payments, Noon.AddSeconds(1), TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<ProposalChangedMeanwhileException>(async () => await stores.Proposals.SaveAsync(loaded, token));
        Assert.Null(await stores.Proposals.FindAsync(new ProposalId("p-1"), Payments, token));
    }

    [Fact]
    public async Task A_proposal_longer_than_the_store_keeps_is_refused_asynchronously()
    {
        var token = TestContext.Current.CancellationToken;
        var examples = new string('x', FileProposalStore.MaximumDocumentBytes);
        var tooLong = Aggregate.Submit(new ProposalId("too-long"), Payments,
            new ProposedContent(new ProposalSubject(ApiIdentity.Of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")),
                new ProposedFiles([new ProposedFile("examples/api-pastry-2.0.examples.yaml", examples)]), new CoverageReport([])),
            [ReviewItem.Pending(new ReviewItemKey(new OperationKey("GET /pastry"), new ItemName("nominal")), new Provenance("nominal"))], [], []);

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await Start().Proposals.SaveAsync(tooLong, token));
        Assert.Empty(await Start().Proposals.AllInAsync(Payments, token));
    }

    [Fact]
    public async Task A_new_proposed_contract_saved_asynchronously_never_overwrites_the_one_kept_under_its_id_and_is_read_by_its_team_space_only()
    {
        var token = TestContext.Current.CancellationToken;
        var stores = Start();
        await stores.ProposedContracts.SaveAsync(ProposedContract("payment-webhooks", Noon), token);
        await stores.ProposedContracts.SaveAsync(ProposedContract("payment-webhooks", Noon.AddDays(1)), token);
        await stores.ProposedContracts.SaveAsync(ProposedContract("claims-feed", Noon, Claims), token);

        var again = Start();

        var kept = Assert.Single(await again.ProposedContracts.AllInAsync(Payments, token));
        Assert.Equal(Noon, (await ViewOf(kept)).ProposedAt);
        Assert.Null(await again.ProposedContracts.FindAsync(new ProposedContractId(IdOf("claims-feed")), Payments, token));
        Assert.NotNull(await again.ProposedContracts.FindAsync(new ProposedContractId(IdOf("claims-feed")), Claims, token));
    }

    [Fact]
    public async Task A_proposed_contract_decided_by_another_request_since_it_was_found_is_refused_asynchronously()
    {
        var token = TestContext.Current.CancellationToken;
        var stores = Start();
        await stores.ProposedContracts.SaveAsync(ProposedContract("payment-webhooks", Noon), token);
        var id = new ProposedContractId(IdOf("payment-webhooks"));
        var first = await stores.ProposedContracts.FindAsync(id, Payments, token);
        Assert.NotNull(first);
        var second = await Start().ProposedContracts.FindAsync(id, Payments, token);
        Assert.NotNull(second);
        first.Accept(new DecisionStamp(new Reviewer("Inès"), Noon));
        await stores.ProposedContracts.SaveAsync(first, token);

        second.Reject(new DecisionReason("legacy"), new DecisionStamp(new Reviewer("Malik"), Noon));

        await Assert.ThrowsAsync<ProposalChangedMeanwhileException>(async () => await stores.ProposedContracts.SaveAsync(second, token));
        Assert.Equal(("Inès", Decision.Accepted), ((await ViewOf((await Start().ProposedContracts.FindAsync(id, Payments, token))!)).DecidedBy,
            (await ViewOf((await stores.ProposedContracts.FindAsync(id, Payments, token))!)).State));
    }

    [Fact]
    public async Task An_id_that_is_no_digest_names_no_proposed_contract_asynchronously_and_is_never_kept()
    {
        var token = TestContext.Current.CancellationToken;
        var stores = Start();

        Assert.Null(await stores.ProposedContracts.FindAsync(new ProposedContractId("../payments"), Payments, token));
        await Assert.ThrowsAsync<ArgumentException>(async () => await stores.ProposedContracts.SaveAsync(Domain.Proposal.ProposedContract.Propose(
            new ProposedContractId("../payments"), Payments, Content("payment-webhooks"), Noon), token));
    }

    [Fact]
    public async Task A_proposed_contract_longer_than_the_store_keeps_is_refused_asynchronously()
    {
        var token = TestContext.Current.CancellationToken;
        var document = "openapi: 3.0.3\ninfo: {title: " + new string('x', FileProposalStore.MaximumDocumentBytes) + ", version: 1.0.0}\n";
        var longContract = Domain.Proposal.ProposedContract.Propose(
            new ProposedContractId(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(document)))), Payments,
            new ProposedContractContent(new ProposedFlow(new TrafficFlowName("payment-webhooks"), new ItemName("payment-webhooks.openapi.yaml")),
                new ContractStructure(new ProposedOperations([]), new DocumentText(document))), Noon);

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await Start().ProposedContracts.SaveAsync(longContract, token));
        Assert.Empty(await Start().ProposedContracts.AllInAsync(Payments, token));
    }

    [Fact]
    public async Task Decisions_are_read_in_the_order_they_were_kept_by_their_team_space_only()
    {
        var stores = Start();
        var accepted = Decided("nominal", Verdict.Accepted(), Noon);
        var rejected = Decided("boundary", Verdict.Rejected(new DecisionReason("montant « hors plage »")), Noon.AddMinutes(1));
        await stores.Journal.RecordAsync(Payments, accepted, TestContext.Current.CancellationToken);
        await stores.Journal.RecordAsync(Claims, Decided("other", Verdict.Accepted(), Noon), TestContext.Current.CancellationToken);
        await stores.Journal.RecordAsync(Payments, rejected, TestContext.Current.CancellationToken);

        Assert.Equal([accepted, rejected], await Start().Journal.DecisionsAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Decisions_are_kept_and_read_asynchronously_in_the_order_they_were_kept_by_their_team_space_only()
    {
        var token = TestContext.Current.CancellationToken;
        var stores = Start();
        Assert.Empty(await stores.Journal.DecisionsAsync(Payments, token));
        var accepted = Decided("nominal", Verdict.Accepted(), Noon);
        var rejected = Decided("boundary", Verdict.Rejected(new DecisionReason("montant « hors plage »")), Noon.AddMinutes(1));
        await stores.Journal.RecordAsync(Payments, accepted, token);
        await stores.Journal.RecordAsync(Claims, Decided("other", Verdict.Accepted(), Noon), token);
        await stores.Journal.RecordAsync(Payments, rejected, token);

        Assert.Equal([accepted, rejected], await Start().Journal.DecisionsAsync(Payments, token));
        Assert.Equal(await Start().Journal.DecisionsAsync(Payments, TestContext.Current.CancellationToken), await Start().Journal.DecisionsAsync(Payments, token));
    }

    [Fact]
    public async Task Forgetting_asynchronously_removes_the_proposals_of_that_team_space_submitted_strictly_before_and_keeps_the_others()
    {
        var token = TestContext.Current.CancellationToken;
        var stores = Start();
        Assert.Empty(await stores.Kept.TeamSpacesAsync(token));
        await SubmitAt(stores, "before", Noon.AddSeconds(-1));
        await SubmitAt(stores, "at", Noon);
        await SubmitAt(stores, "claims-before", Noon.AddDays(-1), Claims);

        await stores.Kept.ForgetSubmittedBeforeAsync(Payments, Noon, token);

        Assert.Equal(["at"], await IdsIn(stores, Payments));
        Assert.Equal(["claims-before"], await IdsIn(stores, Claims));
        Assert.Equal([Claims, Payments], await stores.Kept.TeamSpacesAsync(token));
    }

    [Fact]
    public async Task An_automatic_merge_is_found_again_after_a_restart_as_it_was_by_its_team_space_only()
    {
        var token = TestContext.Current.CancellationToken;
        var stores = Start();
        var merging = Merge("merging");
        merging.RequestMerge();
        var stopped = Merge("stopped");
        stopped.Stopped(MergeStopCause.ForgeRefused, "Règle « main » refusée");
        var merged = Merge("merged");
        merged.Merged(new MergeCommit("9f8e7d6"));
        foreach (var merge in (AutomaticMerge[])[Merge("awaiting"), merging, stopped, merged])
        {
            await stores.Merges.SaveAsync(merge, token);
        }

        var again = Start().Merges;

        foreach (var kept in (AutomaticMerge[])[Merge("awaiting"), merging, stopped, merged])
        {
            Assert.Equal(Facts(kept), Facts(await again.FindAsync(kept.ProposalId(), Payments, token)));
        }

        Assert.Null(await again.FindAsync(new ProposalId("awaiting"), Claims, token));
        Assert.Equal(["awaiting", "merging"], (await again.AwaitingAsync(token)).Select(merge => merge.ProposalId().Value).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task An_automatic_merge_saved_again_replaces_the_one_kept()
    {
        var token = TestContext.Current.CancellationToken;
        var stores = Start();
        await stores.Merges.SaveAsync(Merge("p-1"), token);
        var kept = await stores.Merges.FindAsync(new ProposalId("p-1"), Payments, token);
        Assert.NotNull(kept);
        kept.Merged(new MergeCommit("9f8e7d6"));

        await stores.Merges.SaveAsync(kept, token);

        Assert.Empty(await stores.Merges.AwaitingAsync(token));
        Assert.Equal(MergeState.Merged, (await stores.Merges.FindAsync(new ProposalId("p-1"), Payments, token))?.Status().State);
    }

    [Fact]
    public async Task An_automatic_merge_forgotten_leaves_the_others()
    {
        var token = TestContext.Current.CancellationToken;
        var stores = Start();
        await stores.Merges.SaveAsync(Merge("gone"), token);
        await stores.Merges.SaveAsync(Merge("kept"), token);

        await stores.Merges.ForgetAsync(Merge("gone"), token);
        await stores.Merges.ForgetAsync(Merge("never"), token);

        Assert.Equal(["kept"], (await stores.Merges.AwaitingAsync(token)).Select(merge => merge.ProposalId().Value));
    }

    [Fact]
    public async Task An_automatic_merge_is_forgotten_with_its_proposal_only()
    {
        var token = TestContext.Current.CancellationToken;
        var stores = Start();
        await SubmitAt(stores, "before", Noon.AddSeconds(-1));
        await SubmitAt(stores, "at", Noon);
        await stores.Merges.SaveAsync(Merge("before"), token);
        await stores.Merges.SaveAsync(Merge("at"), token);

        await stores.Kept.ForgetSubmittedBeforeAsync(Payments, Noon, token);

        Assert.Null(await stores.Merges.FindAsync(new ProposalId("before"), Payments, token));
        Assert.Equal(["at"], (await stores.Merges.AwaitingAsync(token)).Select(merge => merge.ProposalId().Value));
    }

    /// <summary>Two starts of Foundry on the same state: one waits for the proposal the other holds, and no other proposal.</summary>
    protected async Task ReplicasHoldAProposalOneAfterTheOther()
    {
        var token = TestContext.Current.CancellationToken;
        var first = Provider().GetRequiredService<ProposalLocks>();
        var second = Provider().GetRequiredService<ProposalLocks>();
        TaskCompletionSource held = new();
        TaskCompletionSource done = new();
        var working = first.RunAsync(new ProposalId("p-1"), Payments, () => { held.SetResult(); return done.Task; }, token);
        await held.Task.WaitAsync(TimeSpan.FromSeconds(20), token);

        await second.RunAsync(new ProposalId("p-2"), Payments, () => Task.CompletedTask, token).WaitAsync(TimeSpan.FromSeconds(20), token);
        var waiting = second.RunAsync(new ProposalId("p-1"), Payments, () => Task.CompletedTask, token);
        await Task.Delay(200, token);
        var waited = !waiting.IsCompleted;
        done.SetResult();
        await Task.WhenAll(working, waiting).WaitAsync(TimeSpan.FromSeconds(20), token);

        Assert.True(waited);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(Folder, recursive: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>The adapters of one start of Foundry in this suite's mode.</summary>
    [Fact]
    public async Task The_evolutions_proposed_for_an_API_are_found_again_whole_by_its_name()
    {
        var token = TestContext.Current.CancellationToken;
        var first = Evolution("a1", "acme-payments", "checkout-team", "pour les doubles débits");
        await Evolutions().AddAsync(Evolution("a2", "acme-payments", "orders-team", "pour les commandes"), token);
        await Evolutions().AddAsync(first, token);
        await Evolutions().AddAsync(Evolution("a3", "Acme Orders / v2", "checkout-team", "pour les retours"), token);
        await Evolutions().AddAsync(Evolution("a1", "acme-payments", "checkout-team", "gardée déjà"), token);

        var about = (await Evolutions().AboutAsync([new ApiName("acme-payments"), new ApiName("Acme Orders / v2"), new ApiName("acme-unknown")], token)).OrderBy(evolution => evolution.Id.Value, StringComparer.Ordinal).ToArray();

        Assert.Equal(["a1", "a2", "a3"], about.Select(evolution => evolution.Id.Value));
        Assert.Equal(["a3"], (await Evolutions().AboutAsync([new ApiName("Acme Orders / v2")], token)).Select(evolution => evolution.Id.Value));
        Assert.Empty(await Evolutions().AboutAsync([], token));
        var (filed, subject) = about[0].File();
        Assert.Equal((first.File().Filed, first.File().Subject.Api, "pour les doubles débits"), (filed, subject.Api, subject.Rationale.Reason));
        var change = Assert.Single(subject.Rationale.Changes);
        Assert.Equal((new ContractEdit("b\n", ""), 7), (change.Edit, change.Passage.Line));
        Assert.Equal(Lines, change.Passage.Lines.Stream());
    }

    [Fact]
    public async Task The_evolutions_a_team_space_proposed_are_found_whatever_the_API()
    {
        var token = TestContext.Current.CancellationToken;
        Assert.Empty(await Evolutions().ProposedByAsync(new TeamSpaceId("checkout-team"), token));
        await Evolutions().AddAsync(Evolution("a1", "acme-payments", "checkout-team", "pour les doubles débits"), token);
        await Evolutions().AddAsync(Evolution("a2", "acme-payments", "orders-team", "pour les commandes"), token);
        await Evolutions().AddAsync(Evolution("a3", "Acme Orders / v2", "checkout-team", "pour les retours"), token);

        var proposed = await Evolutions().ProposedByAsync(new TeamSpaceId("checkout-team"), token);

        Assert.Equal(["a1", "a3"], proposed.Select(evolution => evolution.Id.Value).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task The_decision_on_an_evolution_is_kept_whole_and_changes_no_other()
    {
        var token = TestContext.Current.CancellationToken;
        await Evolutions().AddAsync(Evolution("a1", "acme-payments", "checkout-team", "pour les doubles débits"), token);
        await Evolutions().AddAsync(Evolution("a2", "acme-payments", "orders-team", "pour les commandes"), token);
        await Evolutions().AddAsync(Evolution("a3", "acme-payments", "orders-team", "pour les retours"), token);
        var (accepted, rejected) = (await KeptAsync("a1"), await KeptAsync("a2"));
        accepted.Accept(Decider("ines", 1), new PullRequestAddress("https://github.com/payments/apis/pull/7"));
        rejected.Reject(Decider("paul", 2), new DecisionReason("budget « gelé »"));

        await Evolutions().SaveAsync(accepted, token);
        await Evolutions().SaveAsync(rejected, token);

        Assert.Equal(new EvolutionDecision(Decider("ines", 1), new EvolutionOutcome(new PullRequestAddress("https://github.com/payments/apis/pull/7"), DecisionReason.None())), (await KeptAsync("a1")).Decision());
        Assert.Equal(new EvolutionDecision(Decider("paul", 2), new EvolutionOutcome(null, new DecisionReason("budget « gelé »"))), (await KeptAsync("a2")).Decision());
        Assert.Equal("pour les commandes", (await KeptAsync("a2")).File().Subject.Rationale.Reason);
        Assert.Equal(EvolutionState.InReview, (await KeptAsync("a3")).State);
    }

    [Fact]
    public async Task Of_two_decisions_made_at_once_on_an_evolution_only_one_is_kept()
    {
        var token = TestContext.Current.CancellationToken;
        await Evolutions().AddAsync(Evolution("a1", "acme-payments", "checkout-team", "pour les doubles débits"), token);
        var read = new List<ContractEvolution>();
        foreach (var at in Enumerable.Range(1, 8))
        {
            var evolution = await KeptAsync("a1");
            evolution.Reject(Decider("ines", at), DecisionReason.None());
            read.Add(evolution);
        }

        var answers = await Task.WhenAll(read.Select(async evolution => (evolution, Refusal: await Record.ExceptionAsync(() => Evolutions().SaveAsync(evolution, token)))));

        var (won, _) = Assert.Single(answers, answer => answer.Refusal is null);
        Assert.All(answers.Where(answer => answer.evolution != won), answer => Assert.IsType<ProposalChangedMeanwhileException>(answer.Refusal));
        Assert.Equal(won.Decision(), (await KeptAsync("a1")).Decision());
    }

    [Fact]
    public async Task An_evolution_that_was_not_read_from_the_store_is_not_decided()
    {
        var token = TestContext.Current.CancellationToken;
        var evolution = Evolution("a1", "acme-payments", "checkout-team", "pour les doubles débits");
        await Evolutions().AddAsync(evolution, token);

        await Assert.ThrowsAsync<InvalidOperationException>(() => Evolutions().SaveAsync(evolution, token));
    }

    private static DecidingTeam Decider(string reviewer, int minutes) => new(new TeamSpaceId("payments-team"), new DecisionStamp(new Reviewer(reviewer), Noon.AddMinutes(minutes)));

    private async Task<ContractEvolution> KeptAsync(string id) =>
        Assert.Single(await Evolutions().AboutAsync([new ApiName("acme-payments")], TestContext.Current.CancellationToken), evolution => evolution.Id.Value == id);

    private static readonly LineDifference[] Lines = [new(LineChange.Unchanged, "a"), new(LineChange.Removed, "-b"), new(LineChange.Added, "+é")];

    private static ContractEvolution Evolution(string id, string api, string team, string reason) => ContractEvolution.Propose(new EvolutionId(id),
        new FiledEvolution(new EvolutionAuthor(new TeamSpaceId(team), new ProposingAgent("Karim", "claude-code")), Noon.AddMilliseconds(5)),
        new EvolutionSubject(ApiIdentity.Of(api, "2.3.0"), new EvolutionRationale(reason, [new EvolutionChange(new ContractEdit("b\n", ""), new ChangedPassage(7, new LineDifferences(Lines)))])));

    private IContractEvolutionRepository Evolutions() => Provider().GetRequiredService<IContractEvolutionRepository>();

    private Stores Start()
    {
        var provider = Provider();
        return new Stores(provider.GetRequiredService<IProposalRepository>(), provider.GetRequiredService<IKeptProposalsGateway>(),
            provider.GetRequiredService<IProposedContractRepository>(), provider.GetRequiredService<IProposedContractSpacesGateway>(),
            provider.GetRequiredService<IDecisionJournalGateway>(), provider.GetRequiredService<IAutomaticMergeRepository>());
    }

    private ServiceProvider Provider() => new ServiceCollection().AddSingleton<TimeProvider>(clock)
        .AddStateStorageModule(new ConfigurationBuilder().AddInMemoryCollection(Settings()).Build()).BuildServiceProvider();

    private static AutomaticMerge Merge(string proposal) => AutomaticMerge.Awaiting(new ProposalId(proposal), Payments,
        new PullRequestLocation(new PullRequestBranches(RepositoryBranch.Of(Forge.AzureDevOps, "payments/shop/order-api", "main"), new BranchName("foundry/7f3a9c2e")),
            new Uri("https://dev.azure.com/payments/order-api/pullrequest/42"), new PullRequestPin("42", new MergeCommit("a1b2c3d"))), Noon.AddMilliseconds(5));

    private static (PullRequestLocation, DateTimeOffset, MergeStatus)? Facts(AutomaticMerge? merge) =>
        merge is null ? null : (merge.PullRequest(), merge.Since(), merge.Status());

    private async Task SubmitAt(Stores stores, string id, DateTimeOffset submittedAt, TeamSpaceId? teamSpace = null)
    {
        clock.Set(submittedAt);
        await stores.Proposals.SaveAsync(Proposal(id, teamSpace ?? Payments), TestContext.Current.CancellationToken);
    }

    private static async Task<List<string>> IdsIn(Stores stores, TeamSpaceId teamSpace)
    {
        List<string> ids = [];
        foreach (var proposal in await stores.Proposals.AllInAsync(teamSpace, TestContext.Current.CancellationToken))
        {
            ids.Add(await StoredProposalOf(proposal));
        }

        return ids;
    }

    private static async Task<string> StoredProposalOf(Aggregate proposal) =>
        (await new RetrieveProposalUseCase(new OneProposal(proposal), Contributor.OfTheTeam).HandleAsync(new RetrieveProposalQuery(new ProposalId("any"), Payments), TestContext.Current.CancellationToken)).ProposalId.Value;

    private static Aggregate Proposal(string id, TeamSpaceId teamSpace) =>
        Aggregate.Submit(
            new ProposalId(id),
            teamSpace,
            new ProposedContent(
                new ProposalSubject(ApiIdentity.Of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")),
                new ProposedFiles([new ProposedFile("examples/api-pastry-2.0.examples.yaml", "kind: APIExamples")]),
                new CoverageReport([])),
            [ReviewItem.Pending(new ReviewItemKey(new OperationKey("GET /pastry"), new ItemName("nominal")), new Provenance("nominal"))],
            [],
            []);

    private static ProposedContract ProposedContract(string flow, DateTimeOffset proposedAt, TeamSpaceId? teamSpace = null) =>
        Domain.Proposal.ProposedContract.Propose(new ProposedContractId(IdOf(flow)), teamSpace ?? Payments, Content(flow), proposedAt);

    private static ProposedContractContent Content(string flow) => new(
        new ProposedFlow(new TrafficFlowName(flow), new ItemName(flow + ".openapi.yaml")),
        new ContractStructure(new ProposedOperations([new ProposedOperation(
            new OperationRoute(new RouteMethod("POST"), new RoutePath("/webhooks/settlements")),
            new OperationEvidence(new CallsSeen(12), new ProposedFields([new ProposedField(
                new FieldPlacement(new BodyPlace("request"), new BodyPath("iban")),
                new FieldSchema(FieldPresence.Required, new FieldTypes([new FieldType("string")])))])))]), new DocumentText(Document(flow))));

    private static string Document(string flow) => "openapi: 3.0.3\ninfo: {title: " + flow + ", version: 1.0.0}\n";

    private static string IdOf(string flow) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Document(flow))));

    protected static async Task<ProposedContractViewModel> ViewOf(ProposedContract contract) =>
        await new RetrieveProposedContractUseCase(new OneProposedContract(contract), Contributor.OfTheTeam).HandleAsync(new RetrieveProposedContractQuery(Payments, "any"), TestContext.Current.CancellationToken);

    private static ProposalItemDecided Decided(string item, Verdict verdict, DateTimeOffset at) =>
        new(new DecidedItem(new ProposalId("proposal-1"), new ReviewItemKey(new OperationKey("POST /payments"), new ItemName(item))),
            new Ruling(verdict, new DecisionStamp(new Reviewer("Inès"), at)));

    private sealed record Stores(IProposalRepository Proposals, IKeptProposalsGateway Kept, IProposedContractRepository ProposedContracts,
        IProposedContractSpacesGateway Spaces, IDecisionJournalGateway Journal, IAutomaticMergeRepository Merges);

    /// <summary>A repository holding that proposal whatever is asked, to read it through the use case.</summary>
    private sealed class OneProposal(Aggregate proposal) : IProposalRepository
    {
        public ValueTask<Aggregate?> FindAsync(ProposalId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult<Aggregate?>(proposal);

        public ValueTask SaveAsync(Aggregate proposal, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask RemoveAsync(ProposalId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<IReadOnlyList<Aggregate>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<Aggregate>>([proposal]);
    }

    /// <summary>A repository holding that proposed contract whatever is asked, to read it through the use case.</summary>
    private sealed class OneProposedContract(ProposedContract contract) : IProposedContractRepository
    {
        public ValueTask<ProposedContract?> FindAsync(ProposedContractId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ProposedContract?>(contract);

        public ValueTask SaveAsync(ProposedContract contract, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<IReadOnlyList<ProposedContract>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ProposedContract>>([contract]);
    }

    private sealed class MovingClock(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset current = now;

        public void Set(DateTimeOffset time) => current = time;

        public override DateTimeOffset GetUtcNow() => current;
    }
}
