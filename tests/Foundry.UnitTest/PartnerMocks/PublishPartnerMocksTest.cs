using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.UnitTest.PartnerMocks;

/// <summary>
/// What a pass of the publication proposes when it does not know everything (FR-604): a mock not written again since a decision
/// stays a few minutes and no more, the mocks of a company that cannot be read stay, and one pull request is never larger than
/// what a forge tells whole. The rest is in <c>partner-mocks.feature</c>.
/// </summary>
public sealed class PublishPartnerMocksTest
{
    private static readonly DateTimeOffset Opened = new(2026, 12, 9, 14, 0, 0, TimeSpan.Zero);
    private static readonly PartnerCompanyId Lumen = new("lumen-bank");

    private readonly SandboxDouble forge = new();
    private readonly Known known = new();
    private readonly FakeTimeProvider clock = new(Opened);

    [Fact]
    public async Task A_mock_not_written_again_since_the_last_decision_stays_five_minutes_and_no_more()
    {
        await ServedAsync("acme-payments");
        known.Decide("acme-payments", Opened.AddHours(1));

        clock.SetUtcNow(Opened.AddHours(1).AddMinutes(5).AddTicks(-1));
        await PassAsync();
        Assert.Empty(forge.Open);
        clock.SetUtcNow(Opened.AddHours(1).AddMinutes(5));
        await PassAsync();
        await PassAsync();

        Assert.Equal([SandboxWorkflow.Path], forge.Main.Keys);
    }

    [Fact]
    public async Task The_mocks_of_a_company_that_cannot_be_read_stay_except_those_the_journal_closed()
    {
        await ServedAsync("acme-orders", "acme-payments");
        known.Unreadable = true;
        known.Decide("acme-orders", Opened.AddHours(1), PartnerDecisionKind.Closing);
        clock.SetUtcNow(Opened.AddDays(1));

        await PassAsync();
        await PassAsync();

        Assert.Equal([SandboxWorkflow.Path, "mocks/acme-payments--lumen-bank/examples.yaml", "mocks/acme-payments--lumen-bank/openapi.json"], forge.Main.Keys);
    }

    [Fact]
    public async Task A_pull_request_with_nothing_left_to_change_is_closed()
    {
        await ServedAsync("acme-payments");
        known.Write("acme-payments", "another text", Opened);
        await new PublishPartnerMocksUseCase(known, known, forge, clock).HandleAsync(new PublishPartnerMocksCommand(PassId.New()), Token);
        Assert.Equal(["foundry/mocks"], forge.Open);

        known.Write("acme-payments", "acme-payments", Opened);
        await PassAsync();

        Assert.Empty(forge.Open);
        Assert.Equal("acme-payments", forge.Main["mocks/acme-payments--lumen-bank/openapi.json"]);
    }

    [Fact]
    public async Task Many_mocks_go_through_one_pull_request_after_the_other()
    {
        await ServedAsync([.. Enumerable.Range(0, 45).Select(index => "acme-" + index.ToString("00", CultureInfo.InvariantCulture))]);

        Assert.Equal([40, 40, 10], forge.Merged.Select(merged => merged.Count));
        Assert.Equal(91, forge.Main.Count);
    }

    // 12 mocks in one pull request, two of them refused: ten are looked at each in its own first, then the two others together.
    [Fact]
    public async Task The_mocks_beside_a_refused_one_are_merged_and_the_refused_ones_wait_alone()
    {
        forge.RefusedMocks.UnionWith(["acme-02--lumen-bank", "acme-11--lumen-bank"]);
        await OpenedAsync([.. Enumerable.Range(0, 12).Select(index => "acme-" + index.ToString("00", CultureInfo.InvariantCulture))]);

        Assert.Equal(["foundry/mock-acme-02--lumen-bank", "foundry/mock-acme-11--lumen-bank"], forge.Open);
        Assert.Equal(1 + (10 * 2), forge.Main.Count);
    }

    [Fact]
    public async Task No_more_than_ten_refused_mocks_wait_apart_and_a_closing_still_goes_through()
    {
        await ServedAsync("acme-payments");
        forge.RefusedMocks.UnionWith(Enumerable.Range(0, 15).Select(index => "acme-" + index.ToString("00", CultureInfo.InvariantCulture) + "--lumen-bank"));
        await OpenedAsync([.. Enumerable.Range(0, 15).Select(index => "acme-" + index.ToString("00", CultureInfo.InvariantCulture))]);
        Assert.Equal(11, forge.Open.Count);

        known.Decide("acme-payments", Opened.AddHours(1), PartnerDecisionKind.Closing);
        clock.SetUtcNow(Opened.AddHours(1));
        await PassAsync();
        await PassAsync();

        Assert.Equal([SandboxWorkflow.Path], forge.Main.Keys);
    }

    // Ten wait each in its own pull request, two have none: what they served before a mask goes all the same.
    [Fact]
    public async Task Every_refused_mock_a_decision_outdates_is_removed_whatever_their_number()
    {
        var apis = Apis(12);
        await ServedAsync(apis);
        forge.RefusedMocks.UnionWith(apis.Select(api => api + "--lumen-bank"));

        await MaskedAsync(apis);

        Assert.Equal([SandboxWorkflow.Path], forge.Main.Keys);
    }

    [Fact]
    public async Task Every_mock_whose_new_version_alone_is_refused_stays_as_it_was()
    {
        var apis = Apis(12);
        await ServedAsync(apis);
        forge.RefusedMocks.UnionWith(apis.Select(api => api + "--lumen-bank"));

        foreach (var api in apis)
        {
            known.Write(api, "a new version", Opened);
        }

        await PassesAsync(20);

        Assert.Equal(1 + (12 * 2), forge.Main.Count);
        Assert.DoesNotContain("a new version", forge.Main.Values);
    }

    // Refused by a mask first, then written again by a new version refused too: what is served is older than the mask still.
    [Fact]
    public async Task A_new_version_after_a_mask_does_not_make_what_was_served_before_the_mask_right()
    {
        await ServedAsync("acme-payments");
        forge.RefusedMocks.Add("acme-payments--lumen-bank");
        known.Decide("acme-payments", Opened.AddHours(1));
        known.Write("acme-payments", "masked", Opened.AddHours(1));
        known.Write("acme-payments", "masked, a new version", Opened.AddHours(1));
        clock.SetUtcNow(Opened.AddHours(1));

        await PassesAsync(8);

        Assert.Equal([SandboxWorkflow.Path], forge.Main.Keys);
    }

    // A closing alone: its check does not succeed once, and nobody looks at it.
    [Fact]
    public async Task A_refused_removal_is_proposed_again_five_minutes_later_and_not_before()
    {
        await ServedAsync("acme-payments");
        known.Decide("acme-payments", Opened.AddHours(1), PartnerDecisionKind.Closing);
        clock.SetUtcNow(Opened.AddHours(1));
        forge.FailingChecks = 1;
        await PassAsync();
        var proposed = forge.Proposals;

        clock.Advance(TimeSpan.FromMinutes(5) - TimeSpan.FromTicks(1));
        await PassAsync();
        Assert.Equal(proposed, forge.Proposals);
        clock.Advance(TimeSpan.FromTicks(1));
        await PassAsync();
        await PassAsync();

        Assert.Equal(proposed + 1, forge.Proposals);
        Assert.Equal([SandboxWorkflow.Path], forge.Main.Keys);
    }

    [Fact]
    public async Task A_refused_mock_is_proposed_again_half_an_hour_later_and_not_before()
    {
        forge.ChecksFail = true;
        await OpenedAsync("acme-payments");
        var proposed = forge.Proposals;
        forge.ChecksFail = false;

        clock.Advance(TimeSpan.FromMinutes(30) - TimeSpan.FromTicks(1));
        await PassAsync();
        Assert.Equal(proposed, forge.Proposals);
        clock.Advance(TimeSpan.FromTicks(1));
        await PassAsync();
        await PassAsync();

        Assert.Empty(forge.Open);
        Assert.Equal(1 + 2, forge.Main.Count);
    }

    [Fact]
    public async Task An_instance_without_a_GitHub_App_writes_nowhere()
    {
        known.Decide("acme-payments", Opened);
        var refusal = await Assert.ThrowsAsync<SandboxForgeNotServedException>(() =>
            new PublishPartnerMocksUseCase(known, known, new NoSandboxForge(), clock).HandleAsync(new PublishPartnerMocksCommand(PassId.New()), Token));

        Assert.Equal(Forge.GitHub, refusal.Forge);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static string[] Apis(int count) => [.. Enumerable.Range(0, count).Select(index => "acme-" + index.ToString("00", CultureInfo.InvariantCulture))];

    /// <summary>A mask on each of these APIs an hour later, their mocks written again, and what a few passes make of them.</summary>
    private async Task MaskedAsync(params string[] apis)
    {
        clock.SetUtcNow(Opened.AddHours(1));
        foreach (var api in apis)
        {
            known.Decide(api, Opened.AddHours(1));
            known.Write(api, api + " masked", Opened.AddHours(1));
        }

        await PassesAsync(10);
    }

    private async Task PassesAsync(int count)
    {
        for (var pass = 0; pass < count; pass++)
        {
            await PassAsync();
        }
    }

    /// <summary>These APIs open to Lumen Bank, their mocks merged into the sandbox repository.</summary>
    private async Task ServedAsync(params string[] apis)
    {
        await OpenedAsync(apis);
        Assert.Empty(forge.Open);
    }

    /// <summary>These APIs open to Lumen Bank, their mocks written, and what a few passes make of them.</summary>
    private async Task OpenedAsync(params string[] apis)
    {
        foreach (var api in apis)
        {
            known.Decide(api, Opened);
            known.Write(api, api, Opened);
        }

        await PassAsync();
        if (!forge.Main.ContainsKey(SandboxWorkflow.Path))
        {
            forge.MergeWorkflow();
        }

        await PassesAsync(6);
    }

    /// <summary>A pass of Foundry, then a minute of the CI, whose Microcks does not matter here.</summary>
    private async Task PassAsync()
    {
        forge.MicrocksUnavailable = true;
        await new PublishPartnerMocksUseCase(known, known, forge, clock).HandleAsync(new PublishPartnerMocksCommand(PassId.New()), Token);
        forge.Minute(clock.GetUtcNow());
    }

    /// <summary>All the publication reads, held in memory.</summary>
    private sealed class Known : IPartnerMockPublicationSources, IKeptPartnerDecisionsGateway
    {
        private readonly List<PartnerDecision> decisions = [];
        private readonly SortedDictionary<string, PartnerMock> mocks = new(StringComparer.Ordinal);

        internal bool Unreadable { get; set; }

        internal void Decide(string api, DateTimeOffset at, PartnerDecisionKind kind = PartnerDecisionKind.Opening) =>
            decisions.Add(new PartnerDecision(new PartnerMove(new PartnerOpening(new ApiName(api), Lumen), kind), new PartnerDecisionTrace(new PartnerDecider("Inès"), at)));

        internal void Write(string api, string contract, DateTimeOffset decidedAt)
        {
            var files = new PartnerMockFiles(new ApiVersion("2.3.0"), contract, "examples", new PartnerMockCounts(1, 1));
            mocks[api] = mocks.GetValueOrDefault(api) is { } former && former.Dates.DecidedAt == decidedAt
                ? former.Renewed(files, decidedAt)
                : new PartnerMock(new ApiName(api), PartnerMockName.Of(new ApiName(api), Lumen), files, new PartnerMockDates(decidedAt, decidedAt));
        }

        public Task<SandboxRepository?> CurrentAsync(CancellationToken cancellationToken) => Task.FromResult<SandboxRepository?>(
            new SandboxRepository(new RepositoryName(Forge.GitHub, "acme-org/sandbox"), new PartnerDecisionTrace(new PartnerDecider("Thomas"), Opened)));

        public Task<Application.Catalogue.PartnerMocks?> MocksOfAsync(PartnerCompanyId company, CancellationToken cancellationToken) =>
            Task.FromResult(Unreadable ? null : new Application.Catalogue.PartnerMocks(mocks.Values.ToValueList()));

        Task<PartnerCompanies> IPartnerCompaniesGateway.ReadAsync(CancellationToken cancellationToken) =>
            Task.FromResult(PartnerCompanies.Of([new PartnerDeclaration(new FederatedCompany(new PartnerCompany(Lumen, "Lumen Bank"), new PartnerFederation(PartnerIssuer.Of("https://sso.lumen-bank.example"), null)), null)]));

        public Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) => Task.FromResult(PrivateApis.None);

        public SandboxWorkflow Workflow() => new([new SandboxText(SandboxWorkflow.Path, "on: push")]);

        public SandboxWords WordsOfWorkflow() => new("workflow", "body");

        public SandboxWords WordsOf(IReadOnlyList<string> written, IReadOnlyList<string> removed) => new("mocks", "body");

        Task<PartnerDecisions> IKeptPartnerDecisionsGateway.ReadAsync(CancellationToken cancellationToken) => Task.FromResult(PartnerDecisions.Of(decisions));

        public Task<PartnerMaskDecisions> ReadMasksAsync(CancellationToken cancellationToken) => Task.FromResult(PartnerMaskDecisions.None);
    }
}
