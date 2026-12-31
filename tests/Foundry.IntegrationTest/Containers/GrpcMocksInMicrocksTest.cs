using System.Text.Json;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// What the mock of a gRPC method answers to the message of each of its examples (FR-104, FR-105), against the shared Microcks of the run: what
/// Foundry says of it, the first word of the name of each example, is compared with what <c>grpcurl</c> receives when a shell runs its command.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class GrpcMocksInMicrocksTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Service = "acme.lab.v1.LabService";
    private const string GrpcurlImage = "fullstorydev/grpcurl:v1.9.3-alpine";

    private static readonly ApiIdentity Lab = ApiIdentity.Of(Service, "v1");

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_mock_answers_the_message_of_each_example_as_Foundry_says()
    {
        var mocks = await MocksAsync();

        Assert.Equal(
            [
                "One Fields id,page", "Snake Fields lang", "Scalars Fields s,i,l,b,d,k,o,f,u,x,y", "Listed Fields id", "Nested Same ", "Nothing Same ", "Bare Fields id,page", "Ruled Untold ",
                "Constrained Fields id,page", "Watch Fields id,page", "Send Fields id,page", "Rich Fields id,page", "Typed Same ", "Unused Fields id,page",
            ],
            mocks.Select(mock => $"{mock.Method} {mock.Choice} {string.Join(',', mock.Compared)}"));
        await using var shell = new ContainerBuilder(GrpcurlImage).WithEntrypoint("/bin/sh", "-c", "sleep 600").Build();
        await shell.StartAsync(Stop);
        var address = GrpcMockAddress.Given($"http://{infrastructure.Microcks.IpAddress}:9090")!;
        List<string> wrong = [];
        foreach (var (mock, example) in mocks.SelectMany(mock => mock.Examples.Select(example => (mock, example))))
        {
            // The command is always asked for, even where Foundry gives none: what it says instead is proven too.
            var ran = await shell.ExecAsync(["/bin/sh", "-c", new GrpcExampleCall(example.Request, GrpcAnswered.Untold).CommandTo(address, $"{Service}/{mock.Method}")!], Stop);
            var expected = example.Answer == GrpcMockAnswer.Another ? mock.Examples.Single(other => other.Name == example.Given) : example;
            if (!example.Name.StartsWith(example.Answer.ToString(), StringComparison.OrdinalIgnoreCase) || !IsGiven(example.Answer, expected, ran))
            {
                wrong.Add($"{mock.Method} {example.Name}: {example.Answer} {example.Given} {example.Error} {example.Request} => {ran.Stdout} {ran.Stderr}");
            }
        }

        Assert.True(wrong.Count == 0, string.Join('\n', wrong));
    }

    private static bool IsGiven(GrpcMockAnswer answer, GrpcMockExample expected, ExecResult ran) => answer switch
    {
        GrpcMockAnswer.Unsent => ran.ExitCode != 0 && (ran.Stderr.Contains("getting request data", StringComparison.Ordinal) || ran.Stderr.Contains("contained more than 1 message", StringComparison.Ordinal)),
        GrpcMockAnswer.Failed when expected.Name.EndsWith("several", StringComparison.Ordinal) => ran.Stderr.Contains("Code: Internal", StringComparison.Ordinal) && ran.Stderr.Contains("Too many requests", StringComparison.Ordinal),
        GrpcMockAnswer.Failed => ran.Stderr.Contains("Code: Unknown", StringComparison.Ordinal) && ran.Stderr.Contains("Unexpected throwable", StringComparison.Ordinal),
        GrpcMockAnswer.Untold => true,
        _ when expected.Error is { } error => ran.Stderr.Contains("Code: " + error.Replace("_", string.Empty, StringComparison.Ordinal) + "\n", StringComparison.OrdinalIgnoreCase),
        _ => ran.ExitCode == 0 && NameIn(ran.Stdout) == NameIn(expected.Response),
    };

    /// <summary>What tells the responses of the file apart: their <c>name</c>, none for those that only try the types.</summary>
    private static string? NameIn(string message) => JsonDocument.Parse(message).RootElement.TryGetProperty("name", out var name) ? name.ToString() : null;

    private async Task<IReadOnlyList<GrpcMethodMock>> MocksAsync()
    {
        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/grpc-mocks/lab.proto"));
        infrastructure.Microcks.ImportAsSecondaryArtifact(SharedInfrastructure.Simulation("reference/grpc-mocks/lab.metadata.yaml"));
        infrastructure.Microcks.ImportAsSecondaryArtifact(SharedInfrastructure.Simulation("reference/grpc-mocks/lab.examples.yaml"));
        var reader = new MicrocksRestGrpc(new MicrocksReads(infrastructure.Microcks.GetHttpEndpoint(), TimeSpan.FromSeconds(30), MicrocksServiceAccount.Anonymous()));
        return (await reader.GrpcMocksOfAsync(Lab, (await reader.GrpcServiceOfAsync(Lab, Stop))!.Descriptor, Stop))!;
    }
}
