using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.PartnerChanges;

namespace Foundry.UnitTest.Visibility;

/// <summary>
/// What anyone reads, without signing in, of the texts of a contract (<see cref="ProjectPublicCatalogueUseCase"/>, A5.2, FR-607), beyond
/// the scenarios: which names are read anyway, and that the names nobody outside may read are read once for a pass.
/// </summary>
public sealed class PublicContractTextsTest : IDisposable
{
    private static readonly DateTimeOffset Pass = new(2026, 12, 20, 8, 10, 0, TimeSpan.Zero);
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly ApiIdentity Orders = ApiIdentity.Of("acme-orders", "1.0.0");
    private static readonly PartnerCompany Norda = new(new PartnerCompanyId("norda-bank"), "Norda Bank");
    private static readonly CatalogueFieldRules NoRule = new([], null, null, null, null, null, null, null);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-public-texts-").FullName;
    private readonly TeamsKnown teams = new("payments-team", "checkout-service", "refunds", "amount");

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public async Task Each_text_of_a_contract_is_judged_and_the_names_it_bears_withhold_none()
    {
        var read = await ProjectedAsync([Owned(Payments)], new CatalogueOperationDescription(
        [
            Refunds("Les refunds d'un amount.") with { Group = "payments-team" },
        ])
        {
            Description = "Demandez à payments-team.",
            License = new CatalogueLicense("Licence de Norda Bank", null),
        });

        var contract = Assert.Single(read.Apis).Operations!;
        Assert.Equal((null, null), (contract.Description, contract.License));
        Assert.Equal(("Les refunds d'un amount.", null), (contract.Operations[0].Description, contract.Operations[0].Group));
    }

    // The public view shows no response: a name only a response bears is read by nobody there.
    [Fact]
    public async Task The_field_of_a_response_which_this_view_does_not_show_excuses_no_text()
    {
        var contract = new CatalogueOperationDescription([Refunds("Voir checkout-service.")])
        {
            Answers = [new CatalogueAnswer("POST /refunds", "201", ["checkoutService"]) { Body = new CatalogueAnswerBody(true, null, [Field("checkoutService", "response 201")]) }],
        };
        await new FilePartnerDecisionJournal(folder).RecordAsync(new PartnerDecisionId(Guid.NewGuid()), new PartnerMaskDecision(
            new PartnerMaskMove(new ApiMask(Payments.Name, new PartnerMask(new MaskedField(new OperationKey("POST /refunds"), new FieldSpot("body", "note")), null)), PartnerMaskKind.Masking),
            new PartnerDecisionTrace(new PartnerDecider("Inès"), Pass)), Token);

        var read = Assert.Single((await ProjectedAsync([Owned(Payments)], contract)).Apis).Operations!;

        Assert.Null(read.Operations[0].Description);
        Assert.Empty(read.Answers);
    }

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    public async Task The_name_of_a_public_API_is_read_unless_no_team_owns_it_or_it_is_deleted(bool owned, bool deleted, bool read)
    {
        var orders = owned ? Owned(Orders) : new CatalogueEntry(new ServedApi(Orders, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([]), new ImportDate(null)));

        var view = await ProjectedAsync([Owned(Payments), orders], new CatalogueOperationDescription([Refunds("Comme acme-orders.")]), deleted ? [Orders.Name] : []);

        Assert.Equal(read ? "Comme acme-orders." : null, view.Named(Payments.Name)!.Operations!.Operations[0].Description);
        Assert.Null(view.Named(Orders.Name)!.Operations);
    }

    [Theory]
    [InlineData("Rembourse un paiement.", 1)]
    [InlineData(null, 0)]
    public async Task The_names_are_read_once_for_a_pass_and_not_at_all_while_no_contract_writes_a_text(string? text, int reads)
    {
        await new FileApiOperationsStore(folder).WriteAsync(Orders, new CatalogueOperationDescription([Refunds(text)]), new OperationsTraffic(Pass, []), [], Token);

        await ProjectedAsync([Owned(Payments), Owned(Orders)], new CatalogueOperationDescription([Refunds(text)]));

        Assert.Equal(reads, teams.Reads);
    }

    [Fact]
    public async Task Before_the_first_pass_of_the_catalogue_the_view_is_empty()
    {
        await ProjectAsync(new Kept(null, []));

        Assert.Equal((null, 0), ((await Store.ReadAsync(Token))!.VerifiedAt, (await Store.ReadAsync(Token))!.Apis.Count));
    }

    private FilePublicCatalogueStore Store => new(folder);

    private async Task<PublicCatalogueView> ProjectedAsync(IReadOnlyList<CatalogueEntry> entries, CatalogueOperationDescription payments, params ApiName[] deleted)
    {
        await new FileApiOperationsStore(folder).WriteAsync(Payments, payments, new OperationsTraffic(Pass, []), [], Token);
        foreach (var entry in entries)
        {
            await new FileVisibilityJournal(folder).RecordAsync(entry.Name(), new VisibilityDecisionId(Guid.NewGuid()), new VisibilityDecision(
                new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Public), new VisibilityTrace(new VisibilityDecider("Inès", new TeamSpaceId("payments-team")), Pass)), Token);
        }

        await ProjectAsync(new Kept(InternalCatalogue.Of([.. entries], Pass), deleted));
        return (await Store.ReadAsync(Token))!;
    }

    private Task ProjectAsync(IKeptCatalogueGateway catalogue) =>
        new ProjectPublicCatalogueUseCase(catalogue, PublicContentOf.Of(new FileApiOperationsStore(folder), teams, Norda), new FileVisibilityJournal(folder), new FilePartnerDecisionJournal(folder), Store)
            .HandleAsync(new ProjectPublicCatalogueCommand(PassId.New()), Token);

    private static CatalogueEntry Owned(ApiIdentity api) => new(new ServedApi(api, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null)));

    private static CatalogueOperation Refunds(string? description) => new("POST /refunds", "refunds.create", null, [Field("amount", "body"), Field("note", "body")]) { Description = description };

    private static CatalogueField Field(string name, string place) => new(name, place, new CatalogueFieldType("string", null, null, null), false, NoRule);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private sealed class Kept(InternalCatalogue? catalogue, IReadOnlyCollection<ApiName> deleted) : IKeptCatalogueGateway
    {
        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(catalogue);

        public Task<IReadOnlySet<ApiName>> DeletedAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlySet<ApiName>>(deleted.ToHashSet());
    }
}
