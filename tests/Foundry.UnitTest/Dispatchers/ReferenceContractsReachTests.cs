// #626: the rule "an example its own request does not reach is a generation error" holds on every contract of tests/Resources
// Foundry reads: the generation of a pipeline, with every technique that needs no other input than the contract, leaves no
// example unreached in the mock. A contract the reader refuses (the hostile ones, the halves of a correction) is left out.
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.ApiMetadata;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Plugin;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.PipelineGeneration;
using Foundry.UnitTest.TeamSpace;

namespace Foundry.UnitTest.Dispatchers;

public sealed class ReferenceContractsReachTests
{
    private static readonly TeamSpaceId Team = new("reach");
    private static readonly string[] Techniques = ["nominal", "declared-error", "boundary-values", "equivalence-partitions", "state-transitions"];

    [Fact]
    public async Task EveryGeneratedExampleOfTheReferenceContractsIsReachedByItsOwnRequest()
    {
        var unreached = new List<string>();
        var read = 0;
        foreach (var contract in Contracts())
        {
            if (await GenerateAsync(contract) is not { } generated)
            {
                continue;
            }

            read++;
            unreached.AddRange(generated.Dispatchers.Unreachable.Select(example =>
                Path.GetFileName(contract) + " " + example.Operation + " " + example.Example + " → " + example.Reached));
        }

        Assert.True(read >= 60, read + " reference contracts read");
        Assert.True(unreached.Count == 0, string.Join("\n", unreached));
    }

    private static IEnumerable<string> Contracts() =>
        Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Dispatchers", "reference"), "*.yaml", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .Where(file => File.ReadLines(file).Any(line => line.StartsWith("openapi:", StringComparison.Ordinal)));

    private static async Task<PipelineExamples?> GenerateAsync(string contract)
    {
        var folder = new InMemoryTeamFolder();
        folder.Configure(Team, "4211");
        var reads = new ExampleGenerationReads(
            new TeamGenerationSettings(new TeamSpaceSettings(folder, new NoTeamAiChoices())), new OpenApiContractReader(),
            new YamlApiExamplesWriter(), new SeededDrawSource(), AlgorithmCatalog.Of(new RegisteredAlgorithmDeclarations().Declared()));
        try
        {
            return await new GeneratePipelineExamplesUseCase(reads, new YamlApiMetadataWriter(), new EmptyMetadataFolder(), Contributor.OfTheTeam).GenerateAsync(
                new GenerateExamplesQuery("reach", Team, new ContractDocument(Path.GetFileName(contract), File.ReadAllText(contract)),
                    [.. Techniques.Select(Technique.WithText)]),
                TestContext.Current.CancellationToken);
        }
        catch (ContractNotSupportedException)
        {
            return null;
        }
        catch (ContractWithoutOperationException)
        {
            return null;
        }
    }
}
