using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;
using Microcks.Testcontainers;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The mock of an Events API read from a real Microcks whose feature <c>async-api</c> is switched on, as an instance that sends messages has it:
/// its examples, the interval and the protocols of each operation, and the address of the broker as its console shows it.
/// </summary>
public sealed class SendingMicrocksTest : IAsyncLifetime
{
    private const string Contract = """
        asyncapi: 2.6.0
        info: {title: Claims events, version: 1.0.0}
        defaultContentType: application/json
        channels:
          claims/declared:
            subscribe:
              x-microcks-operation: {delay: 10}
              bindings: {kafka: {key: {type: string}}}
              message:
                headers: {type: object, properties: {correlationId: {type: string}}}
                payload: {type: object, properties: {claimId: {type: string}}}
                examples:
                  - {name: burst pipe, headers: {correlationId: c-1}, payload: {claimId: CLM-1}}
          claims/{country}/closed:
            parameters: {country: {schema: {type: string, examples: ['fr:fr', 'de:de']}}}
            bindings: {ws: {method: POST}}
            subscribe:
              message:
                payload: {type: object, properties: {claimId: {type: string}}}
                examples:
                  - {name: fr, payload: {claimId: CLM-2}}
        """;

    private readonly MicrocksContainer microcks = new MicrocksBuilder(SharedInfrastructure.MicrocksImage)
        .WithEnvironment("JDK_JAVA_OPTIONS", "-Xms64m -Xmx512m -XX:+ExitOnOutOfMemoryError -XX:+UseG1GC")
        .WithEnvironment("SPRING_APPLICATION_JSON", """{"features.feature.async-api.enabled":"true","features.feature.async-api.endpoint-KAFKA":"kafka.acme.test:9092"}""")
        .Build();
    private readonly string directory = Directory.CreateTempSubdirectory("claims-events-").FullName;

    public async ValueTask InitializeAsync()
    {
        var token = TestContext.Current.CancellationToken;
        await microcks.StartAsync(token);
        var file = Path.Combine(directory, "claims-events-1.0.0.yaml");
        await File.WriteAllTextAsync(file, Contract, token);
        microcks.ImportAsMainArtifact(file);
    }

    public async ValueTask DisposeAsync()
    {
        await microcks.DisposeAsync();
        Directory.Delete(directory, recursive: true);
    }

    [Fact]
    public async Task It_tells_that_it_sends_the_messages_where_over_what_and_how_often()
    {
        var reads = new MicrocksReads(microcks.GetHttpEndpoint(), TimeSpan.FromSeconds(30), MicrocksServiceAccount.Anonymous());

        var mocks = await new MicrocksRestEventMocks(reads).MocksOfAsync(ApiIdentity.Of("Claims events", "1.0.0"), TestContext.Current.CancellationToken);

        Assert.True(mocks!.Component.Enabled);
        Assert.Equal([3, 10, 30], mocks.Component.Intervals);
        Assert.Contains(new EventMockBroker("KAFKA", "kafka.acme.test:9092"), mocks.Component.Brokers);
        Assert.DoesNotContain(mocks.Component.Brokers, broker => broker.Address.Contains("try.microcks.io", StringComparison.Ordinal));
        var declared = mocks.Operations.Single(operation => operation.Operation == "SUBSCRIBE claims/declared");
        Assert.Equal((10, "KAFKA", false), (declared.EverySeconds, Assert.Single(declared.Protocols), declared.OnRequest));
        var example = Assert.Single(declared.Examples);
        Assert.Equal(("burst pipe", "claims/declared", true), (example.Name, example.Channel, example.OfContract));
        Assert.Equal([KeyValuePair.Create("correlationId", "c-1")], example.Headers);
        Assert.Contains("CLM-1", example.Content, StringComparison.Ordinal);
        var closed = mocks.Operations.Single(operation => operation.Operation == "SUBSCRIBE claims/{country}/closed");
        Assert.Equal((3, "WS"), (closed.EverySeconds, Assert.Single(closed.Protocols)));
        Assert.Equal("claims/fr/closed", Assert.Single(closed.Examples).Channel);
    }
}
