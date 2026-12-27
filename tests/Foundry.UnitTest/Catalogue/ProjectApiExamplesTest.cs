using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The pass keeps the delivered examples on each entry (FR-102, FR-104), beyond catalogue-reviewed-examples.feature: before
/// the first pass of the catalogue it writes nothing; an entry keeps only the examples of its version in force, and the
/// instant of the pass stays the one of the projection.
/// </summary>
public sealed class ProjectApiExamplesTest
{
    private static readonly DateTimeOffset PassedAt = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private readonly KeptCatalogue catalogue = new();

    [Fact]
    public async Task Before_the_first_pass_of_the_catalogue_nothing_is_written()
    {
        await new ProjectApiExamplesUseCase(catalogue, new MergedExamples([Example("2.3.0")])).HandleAsync(new ProjectApiExamplesCommand(PassId.New()), TestContext.Current.CancellationToken);

        Assert.Null(await catalogue.ReadAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task An_entry_keeps_only_the_examples_of_its_version_in_force_and_the_instant_of_the_pass()
    {
        await catalogue.WriteAsync(InternalCatalogue.Of(
        [
            new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-payments", "2.3.0"), ApiProtocol.Rest),
                new ApiImport(ApiOwner.Common(), new ImportDate(null))),
        ], PassedAt), TestContext.Current.CancellationToken);

        await new ProjectApiExamplesUseCase(catalogue, new MergedExamples([Example("2.3.0"), Example("2.2.0")])).HandleAsync(new ProjectApiExamplesCommand(PassId.New()), TestContext.Current.CancellationToken);

        var kept = (await catalogue.ReadAsync(TestContext.Current.CancellationToken));
        Assert.Equal(PassedAt, kept?.ProjectedAt);
        Assert.Equal(["2.3.0"], Assert.Single(kept!.Entries).Examples.All.Select(example => example.Example.Name));
    }

    private static MergedApiExample Example(string version) => new(
        ApiIdentity.Of("acme-payments", version), "refunds.create", version, "nominal", "201", ["dictionary"], "Inès Garnier",
        PassedAt.AddDays(-4), PassedAt.AddDays(-3));

    private sealed class MergedExamples(IReadOnlyList<MergedApiExample> merged) : IMergedExamplesGateway
    {
        public ValueTask<MergedApiExamples> MergedAsync(CancellationToken cancellationToken) => ValueTask.FromResult(new MergedApiExamples(merged, ReadWhole: true));
    }
}
