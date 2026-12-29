using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.PartnerChanges;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.Visibility;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.UnitTest.PartnerMasks;

/// <summary>
/// The writing of the views a person outside the company reads, while a mask is put (FR-602, Q4): a pass that read before the
/// decision never writes after the one that read it, for the partner companies as for the « public » view.
/// </summary>
public sealed class OpenViewsProjectionTest : IDisposable
{
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly OperationKey Delete = new("DELETE /methods/{id}");
    private static readonly PartnerDecisionTrace Trace = new(new PartnerDecider("Inès"), new DateTimeOffset(2026, 12, 14, 10, 5, 0, TimeSpan.Zero));
    private static readonly PartnerCompany Lumen = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-open-views-").FullName;
    private readonly FileVisibilityJournal visibilities;
    private readonly VisibleKeptCatalogue catalogue;
    private readonly HeldOperations operations;
    private readonly FilePartnerDecisionJournal journal;

    public OpenViewsProjectionTest()
    {
        visibilities = new FileVisibilityJournal(folder);
        catalogue = new VisibleKeptCatalogue(new FileCatalogueStore(folder), visibilities);
        operations = new HeldOperations(new FileApiOperationsStore(folder));
        journal = new FilePartnerDecisionJournal(folder);
    }

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public async Task A_pass_of_the_partner_views_that_read_before_a_mask_does_not_bring_the_masked_operation_back()
    {
        await SeedAsync();
        var store = new FilePartnerCatalogueStore(folder);
        var project = new ProjectPartnerCataloguesUseCase(catalogue, PartnerContentOf.Of(operations), journal, new PartnersOf(Lumen), store);

        await MaskDuringAsync(() => project.HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Token));

        Assert.Empty(Assert.Single((await store.ReadAsync(Lumen.Id, Token))!.Contents).Contract.Operations);
    }

    [Fact]
    public async Task A_pass_of_the_public_view_that_read_before_a_mask_does_not_bring_the_masked_operation_back()
    {
        await SeedAsync();
        var store = new FilePublicCatalogueStore(folder);
        var publish = new ProjectPublicCatalogueUseCase(catalogue, PublicContentOf.Of(operations), visibilities, journal, store);

        await MaskDuringAsync(() => publish.HandleAsync(new ProjectPublicCatalogueCommand(PassId.New()), Token));

        Assert.Empty(Assert.Single((await store.ReadAsync(Token))!.Apis).Operations!.Operations);
    }

    [Fact]
    public async Task A_pass_that_failed_lets_the_next_one_run()
    {
        await SeedAsync();
        var store = new FilePartnerCatalogueStore(folder);
        var project = new ProjectPartnerCataloguesUseCase(catalogue, PartnerContentOf.Of(operations), journal, new PartnersOf(Lumen), store);
        operations.Fails = true;
        await Assert.ThrowsAsync<IOException>(() => project.HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Token));
        operations.Fails = false;

        await project.HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Token).WaitAsync(TimeSpan.FromSeconds(30), Token);

        Assert.Single((await store.ReadAsync(Lumen.Id, Token))!.Contents);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_pass_after_a_mask_writes_the_partner_views_and_the_public_one_each_whatever_became_of_the_other(bool partnersFail)
    {
        await SeedAsync();
        var (partners, open) = (new FilePartnerCatalogueStore(folder), new FilePublicCatalogueStore(folder));
        var (failing, sound) = (new HeldOperations(operations) { Fails = true }, operations);
        using var provider = new ServiceCollection()
            .AddSingleton(new ProjectPartnerCataloguesUseCase(catalogue, PartnerContentOf.Of(partnersFail ? failing : sound), journal, new PartnersOf(Lumen), partners))
            .AddSingleton(new ProjectPublicCatalogueUseCase(catalogue, PublicContentOf.Of(partnersFail ? sound : failing), visibilities, journal, open))
            .BuildServiceProvider();

        var failed = await Assert.ThrowsAsync<AggregateException>(() => CatalogueModule.PartnerProjectionPassOf(provider)(PassId.New(), Token));

        Assert.IsType<IOException>(Assert.Single(failed.InnerExceptions));
        Assert.Equal((!partnersFail, partnersFail), (await partners.ReadAsync(Lumen.Id, Token) is not null, await open.ReadAsync(Token) is not null));
    }

    /// <summary>A pass held once it read the journals, then the mask, then the pass the decision asks for, which waits for the first.</summary>
    private async Task MaskDuringAsync(Func<Task> project)
    {
        var release = operations.Hold();
        var running = project();
        await operations.Reached.WaitAsync(TimeSpan.FromSeconds(30), Token);
        await journal.RecordAsync(new PartnerDecisionId(Guid.NewGuid()), new PartnerMaskDecision(
            new PartnerMaskMove(new ApiMask(Payments.Name, new PartnerMask(new MaskedOperation(Delete), null)), PartnerMaskKind.Masking), Trace), Token);
        var decided = project();
        // One that did not wait would end here, and the first would then write over it.
        await Task.WhenAny(decided, Task.Delay(TimeSpan.FromMilliseconds(500), Token));
        release.SetResult();
        await Task.WhenAll(running, decided);
    }

    private async Task SeedAsync()
    {
        await new FileCatalogueStore(folder).WriteAsync(InternalCatalogue.Of(
            [new CatalogueEntry(new ServedApi(Payments, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null)))], Trace.At), Token);
        await new FileApiOperationsStore(folder).WriteAsync(Payments, new CatalogueOperationDescription([new CatalogueOperation(Delete.Value, "methods.delete", null, [])]),
            new OperationsTraffic(Trace.At, []), [], Token);
        await journal.RecordAsync(new PartnerDecisionId(Guid.NewGuid()), new PartnerDecision(new PartnerMove(new PartnerOpening(Payments.Name, Lumen.Id), PartnerDecisionKind.Opening), Trace), Token);
        await visibilities.RecordAsync(Payments.Name, new VisibilityDecisionId(Guid.NewGuid()), new VisibilityDecision(
            new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Public), new VisibilityTrace(new VisibilityDecider("Inès", new TeamSpaceId("payments-team")), Trace.At)), Token);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>The operations kept, whose next reading waits, and tells that it was asked for.</summary>
    private sealed class HeldOperations(IKeptApiOperationsGateway kept) : IKeptApiOperationsGateway
    {
        private readonly TaskCompletionSource reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private TaskCompletionSource? held;

        public Task Reached => reached.Task;

        public bool Fails { get; set; }

        public TaskCompletionSource Hold() => held = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken)
        {
            if (Fails)
            {
                throw new IOException("the disk is full");
            }

            // Only the first reading waits: a second pass that did not wait for it would read, and write, before it.
            var wait = Interlocked.Exchange(ref held, null);
            if (wait is not null)
            {
                reached.SetResult();
                await wait.Task.WaitAsync(cancellationToken);
            }

            return await kept.ReadAsync(api, cancellationToken);
        }

        public Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) => kept.TrafficOfAsync(api, cancellationToken);

        public Task<IReadOnlyList<ImportedExampleRequest>> ExampleRequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) => kept.ExampleRequestsOfAsync(api, cancellationToken);

        public Task<IReadOnlyList<CatalogueAnswer>> AnswersOfAsync(ApiIdentity api, CancellationToken cancellationToken) => kept.AnswersOfAsync(api, cancellationToken);
    }
}
