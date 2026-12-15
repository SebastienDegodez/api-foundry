using Foundry.Application.PipelineGeneration;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposals;

namespace Foundry.UnitTest.PipelineGeneration;

/// <summary>
/// The query the CLI sends after the export to merge the run's APIMetadata file into the API's (#626 AC-07), beyond the
/// scenarios of pipeline-dispatchers.feature: the API's file is read among the files of its folder; with every proposed
/// dispatcher already fixed in it, nothing is to write; with no file yet, the file is the proposal; a file of another version
/// of the API is refused, never merged into.
/// </summary>
public sealed class PlanMetadataMergeTests
{
    private const string Into = "/repo/apis/quotes/quotes.metadata.yaml";

    private const string Proposal = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIMetadata\nmetadata:\n  name: Quotes\n  version: \"1.0\"\n"
        + "operations:\n  GET /holders/{holderId}:\n    dispatcher: JS\n    dispatcherRules: |-\n      return \"nominal\";\n";

    private const string Karims = "# by hand\napiVersion: mocks.microcks.io/v1alpha1\nkind: APIMetadata\nmetadata:\n  name: Quotes\n  version: \"1.0\"\n"
        + "operations:\n  GET /holders/{holderId}:\n    dispatcher: URI_PARTS\n    dispatcherRules: holderId\n";

    private static readonly ApiIdentity Quotes = ApiIdentity.Of("Quotes", "1.0");

    [Fact]
    public async Task Nothing_is_to_write_when_the_file_already_fixes_every_proposed_dispatcher()
    {
        var merge = await PlanAsync(new FolderFile("/repo/apis/quotes/quotes.examples.yaml", "kind: APIExamples\n"), new FolderFile(Into, Karims));

        Assert.Null(merge.Merged);
    }

    [Fact]
    public async Task With_no_file_yet_the_file_is_the_proposal()
    {
        var merge = await PlanAsync(new FolderFile("/repo/apis/quotes/quotes.examples.yaml", "kind: APIExamples\n"));

        Assert.Equal(Proposal, merge.Merged);
    }

    [Fact]
    public async Task A_file_of_another_version_of_the_api_is_refused_even_when_it_fixes_every_proposed_dispatcher()
    {
        var older = new FolderFile(Into, Karims.Replace("version: \"1.0\"", "version: \"0.9\"", StringComparison.Ordinal));

        await Assert.ThrowsAsync<ExamplesFileNotMergeableException>(() => PlanAsync(older));
    }

    private static Task<MetadataMergeViewModel> PlanAsync(params FolderFile[] files) =>
        new PlanMetadataMergeUseCase(new Folder(files), ProposalModule.ApiMetadataText())
            .HandleAsync(new PlanMetadataMergeQuery(Quotes, new ProposedFile("examples/quotes.metadata.yaml", Proposal), Into), TestContext.Current.CancellationToken);

    private sealed class Folder(IReadOnlyList<FolderFile> files) : IApiExamplesFolderGateway
    {
        public Task<IReadOnlyList<FolderFile>> ReadAsync(string file, CancellationToken cancellationToken) => Task.FromResult(files);
    }
}
