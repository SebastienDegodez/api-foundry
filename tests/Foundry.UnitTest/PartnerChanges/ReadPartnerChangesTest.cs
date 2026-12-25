using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.PartnerChanges;

/// <summary>
/// The « Changements » page of a partner (<see cref="ReadPartnerChangesUseCase"/>, FR-609) and the document it is read from
/// (<see cref="PartnerCatalogueDocuments"/>): what a pass wrote reads back whole, a document written before the changes were
/// holds none, and one whose changes cannot be read counts as none.
/// </summary>
public sealed class ReadPartnerChangesTest : IDisposable
{
    private static readonly PartnerCompanyId Lumen = new("lumen-bank");
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly DateTimeOffset Pass = new(2026, 12, 20, 9, 0, 0, TimeSpan.Zero);
    private static readonly PartnerVersionChanges Version = new(
        new PartnerRelease(new ComparedVersions(new ApiVersion("2.3.0"), new ApiVersion("3.0.0")), new ReleaseStanding(new DateOnly(2027, 3, 31), true)),
        [
            Change("refunds.create", new PartnerGuideText("Envoyez reason.", new CallPair("avant", "après"))),
            Change(null, new PartnerGuideText(null, new CallPair("avant", null))),
            Change("refunds.create", new PartnerGuideText(null, null)),
        ]);

    private static readonly PartnerVersionChanges Merged = new(new PartnerRelease(Version.Release.Versions, new ReleaseStanding(null, false)), Version.Changes);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-partner-changes-page-").FullName;
    private readonly List<string> skipped = [];

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public async Task The_changes_a_pass_wrote_read_back_whole()
    {
        var store = new FilePartnerCatalogueStore(folder, skipped.Add);
        await store.WriteAsync(View(Version, Merged), Token);

        Assert.Equal([Version, Merged], (await store.ReadAsync(Lumen, Token))!.Content(Payments.Name)!.Changes);
        var page = await ReadAsync(PartnerUser.Of(Lumen.Value));
        Assert.Equal([(null, false), (new DateOnly(2027, 3, 31), true)], page.Versions.Select(read => (read.ServedUntil, read.Proposed)).Reverse());
        var version = page.Versions[0];
        Assert.Equal(("acme-payments", "2.3.0", "3.0.0"), (page.Api, version.CurrentVersion, version.ProposedVersion));
        Assert.Equal(["refunds.create", "POST /refunds", "refunds.create"], version.Changes.Select(change => change.Operation));
        Assert.Equal(
            [new PartnerGuideViewModel(new DateOnly(2026, 12, 15), "Envoyez reason.", "avant", "après"), new(new DateOnly(2026, 12, 15), null, "avant", null), new(new DateOnly(2026, 12, 15), null, null, null)],
            version.Changes.Select(change => change.Guide));
    }

    [Fact]
    public async Task A_document_without_change_is_written_as_before_and_its_page_shows_none()
    {
        await new FilePartnerCatalogueStore(folder).WriteAsync(View(), Token);

        Assert.DoesNotContain("changes", await File.ReadAllTextAsync(Document, Token), StringComparison.Ordinal);
        Assert.Empty((await ReadAsync(PartnerUser.Of(Lumen.Value))).Versions);
    }

    [Fact]
    public async Task A_document_written_before_the_open_part_was_shows_none()
    {
        await WriteAsync("""{"company":"lumen-bank","apis":[{"name":"acme-payments","version":"2.3.0","verifiedAt":"2026-12-10T09:00:00Z"}]}""");

        Assert.Empty((await ReadAsync(PartnerUser.Of(Lumen.Value))).Versions);
    }

    [Theory]
    [InlineData("""{"current":"","proposed":"3.0.0","changes":[]}""")]
    [InlineData("""{"current":"2.3.0","changes":[]}""")]
    [InlineData("""{"current":"2.3.0","proposed":"3.0.0"}""")]
    [InlineData("""{"current":"2.3.0","proposed":"3.0.0","changes":[{"key":"POST /refunds","part":"request","location":["body"],"kind":"required","value":"","sign":"added"}]}""")]
    [InlineData("""{"current":"2.3.0","proposed":"3.0.0","changes":[{"key":"","part":"request","location":["body"],"kind":"required","value":"","sign":"added","verdict":"breaking"}]}""")]
    public async Task A_document_whose_changes_cannot_be_read_counts_as_none(string version)
    {
        await WriteAsync("""{"company":"lumen-bank","apis":[{"name":"acme-payments","version":"2.3.0","verifiedAt":"2026-12-10T09:00:00Z","operations":[],"changes":[""" + version + "]}]}");

        Assert.Null(await new FilePartnerCatalogueStore(folder, skipped.Add).ReadAsync(Lumen, Token));
        Assert.Single(skipped);
    }

    [Fact]
    public async Task The_page_is_read_by_a_person_of_a_partner_company_alone_and_nothing_is_found_before_the_first_pass()
    {
        await Assert.ThrowsAsync<NotAPartnerException>(() => ReadAsync(SignedInUser.MemberOf("payments-team")));
        await Assert.ThrowsAsync<PartnerPageNotFoundException>(() => ReadAsync(PartnerUser.Of(Lumen.Value)));
    }

    private string Document => Path.Combine(folder, ".catalogue", "partners", "lumen-bank.json");

    private Task<PartnerChangesViewModel> ReadAsync(IUserAuthorization person) =>
        new ReadPartnerChangesUseCase(new FilePartnerCatalogueStore(folder), person).HandleAsync(new ReadPartnerChangesQuery("acme-payments"), Token);

    private async Task WriteAsync(string document)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Document)!);
        await File.WriteAllTextAsync(Document, document, Token);
    }

    private static PartnerView View(params PartnerVersionChanges[] versions) => new(
        PartnerCatalogue.Of(Lumen, [new PartnerApi(Payments, Pass)]),
        [new PartnerApiContent(Payments.Name, new CatalogueOperationDescription([]), PartnerExamples.Of([])) { Changes = versions }]);

    private static PartnerChange Change(string? operation, PartnerGuideText text) => new(
        new NamedChange(new OperationName(new OperationKey("POST /refunds"), operation is null ? null : new OperationId(operation)),
            PaymentsProposal.Change("request", "body.reason", "required", "string", "added", "breaking")),
        new PartnerGuide(new DateOnly(2026, 12, 15), text));

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
