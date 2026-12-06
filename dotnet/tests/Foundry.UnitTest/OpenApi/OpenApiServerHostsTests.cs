using Foundry.Domain.Design;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.UnitTest.OpenApi;

/// <summary>The hosts and the query keys of a contract, read on the reference contract and on small documents. Port of <c>OpenApiServerHostsTest</c>.</summary>
public sealed class OpenApiServerHostsTests
{
    private readonly OpenApiServerHosts servers = new();

    [Fact]
    public void TheReferenceContractIsServedOnTheApiPastryHost()
    {
        var content = RepositoryFiles.Read("foundry-infrastructure/src/test/resources/reference/pastry-session-har/api-pastry-har.yaml");

        Assert.Equal(["api-pastry.preprod.local"], Hosts(content));
        Assert.Equal(["subscription-key"], servers.QueryKeysOf(new ContractDocument("api-pastry-har.yaml", content)));
    }

    [Fact]
    public void RootPathAndOperationServersAreReadAVariableTakingItsDefault()
    {
        const string content = """
            openapi: 3.0.3
            servers:
              - url: https://{env}.Pastry.local:{port}/v2
                variables:
                  env: {default: preprod}
                  port: {default: "8443"}
              - url: /relative
              - url: http://bad host
            paths:
              /pastry:
                servers:
                  - url: http://paths.local
                parameters: []
                summary: pastries
                get:
                  servers:
                    - url: http://operation.local
                    - url: https://preprod.pastry.local
            """;

        Assert.Equal(["preprod.pastry.local", "paths.local", "operation.local"], Hosts(content));
    }

    [Fact]
    public void ADocumentWithoutServersOrNotReadableGivesNoHost()
    {
        Assert.Empty(Hosts("openapi: 3.0.3\npaths: {}\n"));
        Assert.Empty(Hosts(": : not yaml ["));
        Assert.Empty(Hosts(string.Empty));
        Assert.Empty(Hosts("servers: 12\npaths: []\n"));
    }

    [Fact]
    public void TheApiKeysDeclaredInTheQueryAreNamedTheOthersNot()
    {
        const string content = """
            openapi: 3.0.3
            paths: {}
            components:
              securitySchemes:
                subscription: {type: apiKey, in: query, name: subscription-key}
                header: {type: apiKey, in: header, name: X-Api-Key}
                cookie: {type: apiKey, in: cookie, name: session}
                bearer: {type: http, scheme: bearer}
                unnamed: {type: apiKey, in: query}
            securityDefinitions:
              legacy: {type: apiKey, in: query, name: " legacy_key "}
            """;
        var document = new ContractDocument("openapi.yaml", content);

        Assert.Equal(["subscription-key", "legacy_key"], servers.QueryKeysOf(document));
        Assert.Empty(servers.QueryKeysOf(new ContractDocument("openapi.yaml", ": : not yaml [")));
        Assert.Empty(servers.QueryKeysOf(new ContractDocument("openapi.yaml", "components: 12\n")));
    }

    private IReadOnlyList<string> Hosts(string content) => servers.HostsOf(new ContractDocument("openapi.yaml", content));
}
