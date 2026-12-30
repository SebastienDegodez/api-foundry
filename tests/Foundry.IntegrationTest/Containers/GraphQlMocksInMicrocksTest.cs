using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// What the mock of a GraphQL API answers to the call of each of its examples (FR-104, FR-105), against the shared Microcks of the run: what Foundry says of
/// it is compared with what the mock does.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class GraphQlMocksInMicrocksTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private static readonly ApiIdentity Lab = ApiIdentity.Of("Lab graph", "1.0.0");

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private Uri Microcks => infrastructure.Microcks.GetHttpEndpoint();

    [Fact]
    public async Task The_mock_answers_the_call_of_each_example_as_Foundry_says()
    {
        var mocks = await MocksAsync();

        Assert.Equal(
            [("QUERY one", GraphQlMockChoice.Arguments), ("QUERY rated", GraphQlMockChoice.Arguments), ("QUERY all", GraphQlMockChoice.First), ("QUERY filtered", GraphQlMockChoice.First),
                ("QUERY same", GraphQlMockChoice.Arguments), ("QUERY ruled", GraphQlMockChoice.Rule), ("QUERY held", GraphQlMockChoice.Arguments), ("QUERY listed", GraphQlMockChoice.Arguments), ("MUTATION same", GraphQlMockChoice.Arguments)],
            mocks.Select(mock => (mock.Operation, mock.Choice)));
        Assert.Equal(28, mocks.Sum(mock => mock.Examples.Count));
        foreach (var (mock, example) in mocks.SelectMany(mock => mock.Examples.Select(example => (mock, example))))
        {
            Assert.Equal(example.Name.Split(' ')[0], example.Answer.ToString().ToLowerInvariant());
            var given = await AnswerAsync(example);
            var expected = example.Answer == GraphQlMockAnswer.Another ? mock.Examples.Single(other => other.Name == example.Given) : example;
            Assert.True(example.Answer == GraphQlMockAnswer.Nothing ? !Same(example, given) : Same(expected, given), $"{example.Name}: {given}");
        }
    }

    [Fact]
    public async Task The_command_of_each_example_the_mock_recognises_prints_its_response()
    {
        var mock = MockAddress.OfGraphQl(Microcks, Lab);
        var examples = (await MocksAsync()).SelectMany(operation => operation.Examples).ToList();

        foreach (var example in examples.Where(example => example.Answer == GraphQlMockAnswer.Itself))
        {
            var printed = await PrintedByAsync(new GraphQlExampleCall(RequestOf(example), GraphQlAnswered.Itself).CurlTo(mock)!);
            Assert.True(Same(example.Response, printed), $"{example.Name}: {printed}");
        }
    }

    [Fact]
    public async Task The_mock_gives_the_fields_a_call_asks_for_alone_and_nothing_for_a_value_of_no_example()
    {
        await MocksAsync();
        using var client = new HttpClient();
        var address = MockAddress.OfGraphQl(Microcks, Lab).Value;

        using var asked = await client.PostAsJsonAsync(address, new { query = "query one($id: String) { one(id: $id) { title } }", variables = new { id = "l'été & x=1?" } }, Stop);
        Assert.Equal("""{"data":{"one":{"title":"L'été"}}}""", await asked.Content.ReadAsStringAsync(Stop));
        using var unknown = await client.PostAsJsonAsync(address, new { query = "query one($id: String) { one(id: $id) { title } }", variables = new { id = "unknown" } }, Stop);
        Assert.Equal((400, "No matching response found"), ((int)unknown.StatusCode, await unknown.Content.ReadAsStringAsync(Stop)));
    }

    private async Task<IReadOnlyList<GraphQlOperationMock>> MocksAsync()
    {
        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/graphql-mocks/lab-graph-1.0.0.graphql"));
        infrastructure.Microcks.ImportAsSecondaryArtifact(SharedInfrastructure.Simulation("reference/graphql-mocks/lab-graph-1.0.0.metadata.yaml"));
        infrastructure.Microcks.ImportAsSecondaryArtifact(SharedInfrastructure.Simulation("reference/graphql-mocks/lab-graph-1.0.0.examples.yaml"));
        var reader = new MicrocksRestGraphQl(new MicrocksReads(Microcks, TimeSpan.FromSeconds(30), MicrocksServiceAccount.Anonymous()));
        return (await reader.GraphQlMocksOfAsync(Lab, Stop))!;
    }

    private async Task<string> AnswerAsync(GraphQlMockExample example)
    {
        using var client = new HttpClient();
        using var body = new StringContent(RequestOf(example).Body(), System.Text.Encoding.UTF8, "application/json");
        using var response = await client.PostAsync(new Uri(MockAddress.OfGraphQl(Microcks, Lab).Value), body, Stop);
        return await response.Content.ReadAsStringAsync(Stop);
    }

    private static GraphQlRequest RequestOf(GraphQlMockExample example) => new(example.Query, new GraphQlRequestInput(example.Variables, example.OperationName));

    private static bool Same(GraphQlMockExample example, string answer) => Same(example.Response, answer);

    /// <summary>Whether the mock answered with this response, an alias aside: each example of the file asks for all its response holds.</summary>
    private static bool Same(string response, string answer) => answer.StartsWith('{')
        && JsonElement.DeepEquals(JsonDocument.Parse(response).RootElement, JsonDocument.Parse(answer.Replace("\"mine\":", "\"one\":", StringComparison.Ordinal)).RootElement);

    private static async Task<string> PrintedByAsync(string command)
    {
        var start = new ProcessStartInfo("/bin/sh") { RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add("-c");
        start.ArgumentList.Add(command);
        using var shell = Process.Start(start)!;
        var progress = shell.StandardError.ReadToEndAsync(Stop);
        var printed = await shell.StandardOutput.ReadToEndAsync(Stop);
        await progress;
        await shell.WaitForExitAsync(Stop);
        return printed;
    }
}
