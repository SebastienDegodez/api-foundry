using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.PartnerChanges;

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

        var tab = await TabAsync(Kept(next), SignedInUser.ManagerOf("payments-team"));

        Assert.Equal(PartnerMaskStanding.Hiding, Assert.Single(tab.Masks).Standing);
        Assert.Empty(tab.Maskable);
        await Assert.ThrowsAsync<PartnerMaskTargetUnknownException>(() => DecideAsync(Kept(next), new MaskedField(Refund, new FieldSpot("body", "note")), PartnerMaskKind.Masking));
        await DecideAsync(Kept(next), new MaskedOperation(Refund), PartnerMaskKind.Lifting);
        Assert.Empty((await TabAsync(Kept(next), SignedInUser.ManagerOf("payments-team"))).Masks);
    }

    [Fact]
    public Task A_person_of_another_team_reads_what_is_masked_and_not_what_could_be() => ReadsWhatIsMaskedAlone(SignedInUser.MemberOf("checkout-team"));

    [Fact]
    public Task A_contributor_of_the_owner_team_reads_what_is_masked_and_not_what_could_be() => ReadsWhatIsMaskedAlone(SignedInUser.MemberOf("payments-team"));

    private async Task ReadsWhatIsMaskedAlone(SignedInUser person)
    {
        await DescribeAsync(Payments);
        await DecideAsync(Kept(Payments), new MaskedField(Refund, new FieldSpot("response 201", "score")), PartnerMaskKind.Masking);

        var karim = await TabAsync(Kept(Payments), person);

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

        var tab = await TabAsync(catalogue, SignedInUser.ManagerOf("payments-team"));
        var before = await PartsAsync(catalogue, Refund);
        await DecideAsync(catalogue, new MaskedField(Refund, new FieldSpot("body", "note")), PartnerMaskKind.Masking);
        await DecideAsync(catalogue, new MaskedExample(Refund, "nominal"), PartnerMaskKind.Masking);
        var after = await PartsAsync(catalogue, Refund);

        var (amount, note, score) = (new MaskableFieldViewModel(new("body", null, "amount"), true), new MaskableFieldViewModel(new("body", null, "note"), false), new MaskableFieldViewModel(new("response", "201", "score"), false));
        Assert.Equal([new MaskableOperationViewModel("POST /refunds", "refunds.create"), new MaskableOperationViewModel("GET /refunds", "refunds.list")], tab.Maskable);
        Assert.Equal("POST /refunds", before.Operation);
        Assert.Equal([amount, note, score], before.Fields);
        Assert.Equal(["nominal"], before.Examples);
        Assert.Equal([amount, score], after.Fields);
        Assert.Empty(after.Examples);
        await Assert.ThrowsAsync<PartnerMaskTargetUnknownException>(() => DecideAsync(catalogue, new MaskedExample(Refund, "observe"), PartnerMaskKind.Masking));
    }

    [Fact]
    public async Task The_parts_of_an_operation_are_given_to_its_owner_team_alone_and_of_one_partners_still_see()
    {
        await DescribeAsync(Payments);
        var catalogue = Kept(Payments);

        await Assert.ThrowsAsync<PartnerOpeningReservedToOwnerTeamException>(() => PartsAsync(catalogue, Refund, "checkout-team"));
        await Assert.ThrowsAsync<PartnerOpeningReservedToOwnerTeamException>(() => PartsAsync(new KeptCatalogue(), Refund));
        await Assert.ThrowsAsync<PartnerMaskTargetUnknownException>(() => PartsAsync(catalogue, new OperationKey("GET /purge")));
        await Assert.ThrowsAsync<PartnerMaskTargetUnknownException>(() => PartsAsync(Kept(ApiIdentity.Of("acme-payments", "2.4.0")), Refund));
        await DecideAsync(catalogue, new MaskedOperation(Refund), PartnerMaskKind.Masking);
        await Assert.ThrowsAsync<PartnerMaskTargetUnknownException>(() => PartsAsync(catalogue, Refund));
    }

    /// <summary>« Partners: Manage » comes from the role in the space of the owner team: neither being a member of it nor administering the instance gives it (A2.2).</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_member_of_the_owner_team_who_does_not_administer_it_masks_nothing_and_is_told_the_missing_right(bool administersTheInstance)
    {
        await DescribeAsync(Payments);
        var catalogue = Kept(Payments);
        var user = administersTheInstance ? SignedInUser.AdministratorAndMemberOf("payments-team") : SignedInUser.MemberOf("payments-team");

        var parts = await Assert.ThrowsAsync<PartnersManagementMissingException>(() =>
            new ReadMaskablePartsUseCase(catalogue, operations, journal, user).HandleAsync(new ReadMaskablePartsQuery(Payments.Name, Refund), Token));
        var mask = await Assert.ThrowsAsync<PartnersManagementMissingException>(() =>
            new DecidePartnerMaskUseCase(catalogue, operations, journal, new InstanceClock { Now = Pass }, user)
                .HandleAsync(new DecidePartnerMaskCommand(new PartnerDecisionId(Guid.NewGuid()), Payments.Name, new MaskedOperation(Refund), PartnerMaskKind.Masking, new PartnerDecider("Lucas")), Token));

        Assert.Equal(("payments-team", "payments-team"), (parts.TeamSpace, mask.TeamSpace));
    }

    [Theory]
    [InlineData("nothing", 0)]
    // The description of the operation; « note » is in no other text.
    [InlineData("note", 1)]
    // The description of the API.
    [InlineData("score", 1)]
    // The description of the API, which names a field the masked operation alone holds; its own texts and examples are not counted.
    [InlineData("operation", 1)]
    [InlineData("example", 0)]
    public async Task The_owner_team_is_told_how_many_texts_no_partner_reads_because_they_name_what_is_masked(string masked, int withheld)
    {
        await DescribeAsync(Payments);
        MaskedPart? part = masked switch
        {
            "note" => new MaskedField(Refund, new FieldSpot("body", "note")),
            "score" => new MaskedField(Refund, new FieldSpot("response 201", "score")),
            "operation" => new MaskedOperation(Refund),
            "example" => new MaskedExample(Refund, "nominal"),
            _ => null,
        };
        if (part is not null)
        {
            await DecideAsync(Kept(Payments), part, PartnerMaskKind.Masking);
        }

        Assert.Equal(withheld, (await TabAsync(Kept(Payments), SignedInUser.ManagerOf("payments-team"))).Withheld);
        Assert.Equal(0, (await TabAsync(Kept(Payments), SignedInUser.MemberOf("checkout-team"))).Withheld);
    }

    [Fact]
    public async Task A_group_named_as_what_is_masked_counts_once_and_an_example_whose_name_tells_it_counts()
    {
        await operations.WriteAsync(Payments, new CatalogueOperationDescription([
            new CatalogueOperation(Refund.Value, "refunds.create", "purge", []), new CatalogueOperation("GET /refunds", "refunds.list", "purge", []), new CatalogueOperation("DELETE /refunds", "purge", null, []),
        ]), new OperationsTraffic(Pass, []), [], Token);
        var catalogue = new KeptCatalogue(InternalCatalogue.Of([Entry(Payments, Example("après purge", "nominal"), Example("nominal", "nominal"))], Pass));

        await DecideAsync(catalogue, new MaskedOperation(new OperationKey("DELETE /refunds")), PartnerMaskKind.Masking);

        Assert.Equal(2, (await TabAsync(catalogue, SignedInUser.ManagerOf("payments-team"))).Withheld);
    }

    private Task DescribeAsync(ApiIdentity api)
    {
        var rules = new CatalogueFieldRules([], null, null, null, null, null, null, null);
        var type = new CatalogueFieldType("string", null, null, null);
        return operations.WriteAsync(api, new CatalogueOperationDescription([
            new CatalogueOperation(Refund.Value, "refunds.create", "refunds", [new("amount", "body", type, true, rules), new("note", "body", type, false, rules)])
            {
                Description = "Refunds a payment. The note is for the support.",
            },
            new CatalogueOperation("GET /refunds", "refunds.list", "refunds", []) { Description = "Lists the refunds." },
        ])
        {
            Description = "Payments, each with its score.",
            Answers = [new CatalogueAnswer(Refund.Value, "201", ["score"])],
        }, new OperationsTraffic(Pass, []), [], Token);
    }

    private static KeptCatalogue Kept(ApiIdentity api) => new(InternalCatalogue.Of([Entry(api, Example("nominal", "nominal"), Example("observe", "traffic"))], Pass));

    private static CatalogueEntry Entry(ApiIdentity api, params DeliveredApiExample[] examples) =>
        new CatalogueEntry(new ServedApi(api, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null))).ExaminedAs(ApiExamples.Of(examples));

    private static DeliveredApiExample Example(string name, string technique) => new(new ExampleOfOperation(Refund, name),
        new ExampleTrace(new ExampleMaking(new ExampleAnswer(technique, "201"), new ValueList<string>(["contract"])),
            new ExampleProof(new ExampleEndorsement(new ExampleReviewer("Inès", Pass), Pass), new ExampleReplay(ReplayOutcome.Passed, Pass))));

    private Task DecideAsync(KeptCatalogue catalogue, MaskedPart part, PartnerMaskKind kind) =>
        new DecidePartnerMaskUseCase(catalogue, operations, journal, new InstanceClock { Now = Pass }, SignedInUser.ManagerOf("payments-team"))
            .HandleAsync(new DecidePartnerMaskCommand(new PartnerDecisionId(Guid.NewGuid()), Payments.Name, part, kind, new PartnerDecider("Inès")), Token);

    private Task<PartnerOpeningsViewModel> TabAsync(KeptCatalogue catalogue, IUserAuthorization user) =>
        new ReadPartnerOpeningsUseCase(catalogue, PartnerContentOf.Of(operations), new PartnersOf(Lumen), journal, user).HandleAsync(new ReadPartnerOpeningsQuery(Payments.Name), Token);

    private Task<MaskablePartsViewModel> PartsAsync(KeptCatalogue catalogue, OperationKey operation, string team = "payments-team") =>
        new ReadMaskablePartsUseCase(catalogue, operations, journal, SignedInUser.ManagerOf(team)).HandleAsync(new ReadMaskablePartsQuery(Payments.Name, operation), Token);

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
