// #986: a run merged into the examples file of an API never replaces an example that file already names, so its report and
// its dispatchers tell what the mock will hold: the examples in place, as they are, and the generated ones beside them.
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.ApiMetadata;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Plugin;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.PipelineGeneration;
using Foundry.UnitTest.TeamSpace;

namespace Foundry.UnitTest.Dispatchers;

public sealed partial class ExamplesInPlaceReachTests : IDisposable
{
    private const string Read = "GET /claims/{claimId}";
    private const string Close = "POST /claims/{claimId}/close";
    private static readonly TeamSpaceId Team = new("reach");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-in-place-").FullName;

    [Theory]
    [InlineData("claims.examples.yaml")]
    [InlineData("claims.examples.txt")]
    public async Task TheStatesInPlaceOnOneIdentifierAreReportedUnreachedAndNoRuleIsWrittenForThem(string file)
    {
        var text = StateOfAClaim().Replace(await GeneratedAsync(), match => match.Groups[1].Value + "CL-40365\n")
            .Replace("claimId: " + await NominalAsync() + "\n", "claimId: CL-40365\n", StringComparison.Ordinal);

        var dispatchers = await MergedIntoAsync(file, text);

        Assert.Equal(
            ["state.transitions status declared", "state.transitions status paid", "state.transitions status refused"],
            dispatchers.Unreachable.Where(example => example.Operation == Read).Select(example => example.Example));
        Assert.All(dispatchers.Unreachable, example => Assert.Equal("nominal", example.Reached));
        Assert.DoesNotContain(dispatchers.Written, written => written.Operation == Read);
    }

    [Fact]
    public async Task TheRuleNamesTheIdentifiersAPersonCorrectedInTheFile()
    {
        var text = (await GeneratedAsync()).Replace("claimId: " + await NominalAsync() + "\n", "claimId: CL-555\n", StringComparison.Ordinal);

        var dispatchers = await MergedIntoAsync("claims.examples.yaml", text);

        Assert.Empty(dispatchers.Unreachable);
        Assert.Contains("when path claimId is one of \"CL-555\" → \"nominal\"", Assert.Single(dispatchers.Written, written => written.Operation == Read).Rule);
    }

    [Fact]
    public async Task ABodyWrittenAsJsonTextAndAHeaderAreReadAsTheMockReceivesThem()
    {
        var text = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n  name: Claims API\n  version: \"1.0\"\noperations:\n  " + Close + ":\n"
            + "    nominal:\n      request:\n        parameters:\n          claimId: CL-7\n        headers:\n          X-Desk: north\n        body: '{\"outcome\": \"paid\", \"notes\": [1, 2]}'\n"
            + "      response:\n        status: \"202\"\n    empty:\n    bare: {}\n  odd: text\n";
        File.WriteAllText(Path.Combine(folder, "claims.examples.yaml"), text);
        File.WriteAllText(Path.Combine(folder, "another-version.yaml"), text.Replace("\"1.0\"", "\"0.9\"", StringComparison.Ordinal));
        File.WriteAllText(Path.Combine(folder, "another-kind.yaml"), text.Replace("APIExamples", "APIMetadata", StringComparison.Ordinal));
        File.WriteAllText(Path.Combine(folder, "broken.yaml"), "operations: [unclosed\n");

        var read = await DesignModule.ApiFolderMergedInto(Path.Combine(folder, "claims.examples.yaml"))
            .ReadAsync(ApiIdentity.Of("Claims API", "1.0"), TestContext.Current.CancellationToken);

        Assert.Equal(["nominal", "bare"], read.InPlace.Select(example => example.Key.Name.Value));
        var nominal = read.InPlace[0].Exchange;
        Assert.Equal("{\"outcome\":\"paid\",\"notes\":[1,2]}", nominal.Request.Body!.Json);
        Assert.Equal("\"CL-7\"", nominal.Request.Parameters.Value("claimId")!.Json);
        Assert.Equal("north", nominal.Request.Parameters.Header("X-Desk"));
        Assert.Equal("202", nominal.Response.Status);
        Assert.Null(read.InPlace[1].Exchange.Request.Body);
    }

    public void Dispose() => Directory.Delete(folder, recursive: true);

    private async Task<DispatchersViewModel> MergedIntoAsync(string file, string text)
    {
        var path = Path.Combine(folder, file);
        File.WriteAllText(path, text);
        return (await GenerateAsync(DesignModule.ApiFolderMergedInto(path))).Dispatchers;
    }

    private static async Task<string> GeneratedAsync() => (await GenerateAsync(new EmptyMetadataFolder())).Draft.Files[0].Content;

    private static async Task<string> NominalAsync() => NominalClaim().Match(await GeneratedAsync()).Groups[1].Value;

    private static async Task<PipelineExamples> GenerateAsync(IApiMetadataFolderGateway folder)
    {
        var team = new InMemoryTeamFolder();
        team.Configure(Team, "4211");
        var reads = new ExampleGenerationReads(
            new TeamGenerationSettings(new TeamSpaceSettings(team, new NoTeamAiChoices())), new OpenApiContractReader(),
            new YamlApiExamplesWriter(), new SeededDrawSource(), AlgorithmCatalog.Of(new RegisteredAlgorithmDeclarations().Declared()));
        var contract = Path.Combine(AppContext.BaseDirectory, "Dispatchers", "reference", "claims-api-1.0-with-examples", "claims-api-1.0-with-examples.yaml");
        return await new GeneratePipelineExamplesUseCase(reads, new YamlApiMetadataWriter(), folder).GenerateAsync(
            new GenerateExamplesQuery("in-place", Team, new ContractDocument("claims-api-1.0.yaml", File.ReadAllText(contract)),
                [Technique.Nominal, Technique.DeclaredError, Technique.StateTransitions]),
            TestContext.Current.CancellationToken);
    }

    [GeneratedRegex(@"(state\.transitions status \w+:\s+request:\s+parameters:\s+claimId: )CL-[0-9]{1,6}\n")]
    private static partial Regex StateOfAClaim();

    [GeneratedRegex(@"  GET /claims/\{claimId\}:\s+nominal:\s+request:\s+parameters:\s+claimId: (CL-[0-9]{1,6})\n")]
    private static partial Regex NominalClaim();
}
