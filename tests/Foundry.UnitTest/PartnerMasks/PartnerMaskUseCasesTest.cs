using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;

namespace Foundry.UnitTest.PartnerMasks;

/// <summary>
/// The use cases of the masks beyond the scenarios (FR-602): before the first pass, on an API no pass described, for a person
/// of another team, and on what a partner never sees already, an example the traffic gave.
/// </summary>
public sealed class PartnerMaskUseCasesTest : IDisposable
{
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly OperationKey Refund = new("POST /refunds");
    private static readonly DateTimeOffset Pass = new(2026, 12, 14, 9, 0, 0, TimeSpan.Zero);
    private static readonly PartnerCompany Lumen = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-partner-mask-cases-").FullName;
    private readonly FileApiOperationsStore operations;
    private readonly FilePartnerDecisionJournal journal;

    public PartnerMaskUseCasesTest()
    {
        operations = new FileApiOperationsStore(folder);
        journal = new FilePartnerDecisionJournal(folder);
    }

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public async Task Before_the_first_pass_nothing_can_be_masked()
    {
        await Assert.ThrowsAsync<PartnerOpeningReservedToOwnerTeamException>(() => DecideAsync(new KeptCatalogue(), new MaskedOperation(Refund), PartnerMaskKind.Masking));
        Assert.Empty(await journal.ReadMasksAsync(Token));
    }

    [Fact]
    public async Task An_API_no_pass_described_has_nothing_to_mask_and_keeps_the_masks_it_had()
    {
        await DescribeAsync(Payments);
        await DecideAsync(Kept(Payments), new MaskedOperation(Refund), PartnerMaskKind.Masking);
        var next = ApiIdentity.Of("acme-payments", "2.4.0");

        var tab = await TabAsync(Kept(next), SignedInUser.MemberOf("payments-team"));

        Assert.Equal(PartnerMaskStanding.Hiding, Assert.Single(tab.Masks).Standing);
        Assert.Empty(tab.Maskable);
        await Assert.ThrowsAsync<PartnerMaskTargetUnknownException>(() => DecideAsync(Kept(next), new MaskedField(Refund, new FieldSpot("body", "note")), PartnerMaskKind.Masking));
        await DecideAsync(Kept(next), new MaskedOperation(Refund), PartnerMaskKind.Lifting);
        Assert.Empty((await TabAsync(Kept(next), SignedInUser.MemberOf("payments-team"))).Masks);
    }

    [Fact]
    public async Task A_person_of_another_team_reads_what_is_masked_and_not_what_could_be()
    {
        await DescribeAsync(Payments);
        await DecideAsync(Kept(Payments), new MaskedField(Refund, new FieldSpot("response 201", "score")), PartnerMaskKind.Masking);

        var karim = await TabAsync(Kept(Payments), SignedInUser.MemberOf("checkout-team"));

        Assert.False(karim.Changeable);
        Assert.Empty(karim.Maskable);
        Assert.Equal(new PartnerMaskViewModel("POST /refunds", "refunds.create", new PartnerMaskedFieldViewModel("response", "201", "score"), null), Assert.Single(karim.Masks).Mask);
        Assert.Equal(("Inès", Pass, PartnerMaskKind.Masking), (karim.MaskDecisions[0].By, karim.MaskDecisions[0].At, karim.MaskDecisions[0].Kind));
    }

    [Fact]
    public async Task What_may_be_masked_is_what_partners_see_a_required_field_told_and_an_example_of_the_traffic_left_out()
    {
        await DescribeAsync(Payments);
        var catalogue = Kept(Payments);

        var before = Assert.Single((await TabAsync(catalogue, SignedInUser.MemberOf("payments-team"))).Maskable);
        await DecideAsync(catalogue, new MaskedField(Refund, new FieldSpot("body", "note")), PartnerMaskKind.Masking);
        await DecideAsync(catalogue, new MaskedExample(Refund, "nominal"), PartnerMaskKind.Masking);
        var after = Assert.Single((await TabAsync(catalogue, SignedInUser.MemberOf("payments-team"))).Maskable);

        var (amount, note, score) = (new MaskableFieldViewModel(new("body", null, "amount"), true), new MaskableFieldViewModel(new("body", null, "note"), false), new MaskableFieldViewModel(new("response", "201", "score"), false));
        Assert.Equal(("POST /refunds", "refunds.create"), (before.Operation, before.Name));
        Assert.Equal([amount, note, score], before.Fields);
        Assert.Equal(["nominal"], before.Examples);
        Assert.Equal([amount, score], after.Fields);
        Assert.Empty(after.Examples);
        await Assert.ThrowsAsync<PartnerMaskTargetUnknownException>(() => DecideAsync(catalogue, new MaskedExample(Refund, "observe"), PartnerMaskKind.Masking));
    }

    private Task DescribeAsync(ApiIdentity api)
    {
        var rules = new CatalogueFieldRules([], null, null, null, null, null, null, null);
        var type = new CatalogueFieldType("string", null, null, null);
        return operations.WriteAsync(api, new CatalogueOperationDescription([
            new CatalogueOperation(Refund.Value, "refunds.create", null, [new("amount", "body", type, true, rules), new("note", "body", type, false, rules)])
            {
                ResponseFields = [new("score", "response 201", type, true, rules)],
            },
        ]), new OperationsTraffic(Pass, []), [], Token);
    }

    private static KeptCatalogue Kept(ApiIdentity api) => new(InternalCatalogue.Of([
        new CatalogueEntry(new ServedApi(api, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null)))
            .ExaminedAs(ApiExamples.Of([Example("nominal", "nominal"), Example("observe", "traffic")])),
    ], Pass));

    private static DeliveredApiExample Example(string name, string technique) => new(new ExampleOfOperation(Refund, name),
        new ExampleTrace(new ExampleMaking(new ExampleAnswer(technique, "201"), new ValueList<string>(["contract"])),
            new ExampleProof(new ExampleEndorsement(new ExampleReviewer("Inès", Pass), Pass), new ExampleReplay(ReplayOutcome.Passed, Pass))));

    private Task DecideAsync(KeptCatalogue catalogue, MaskedPart part, PartnerMaskKind kind) =>
        new DecidePartnerMaskUseCase(catalogue, operations, journal, new InstanceClock { Now = Pass }, SignedInUser.MemberOf("payments-team"))
            .HandleAsync(new DecidePartnerMaskCommand(new PartnerDecisionId(Guid.NewGuid()), Payments.Name, part, kind, new PartnerDecider("Inès")), Token);

    private Task<PartnerOpeningsViewModel> TabAsync(KeptCatalogue catalogue, IUserAuthorization user) =>
        new ReadPartnerOpeningsUseCase(catalogue, operations, new PartnersOf(Lumen), journal, user).HandleAsync(new ReadPartnerOpeningsQuery(Payments.Name), Token);

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
