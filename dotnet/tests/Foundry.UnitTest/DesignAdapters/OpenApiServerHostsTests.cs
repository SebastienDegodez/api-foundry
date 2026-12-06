using Foundry.Domain.Design;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.UnitTest.DesignAdapters;

/// <summary>The hosts an OpenAPI document's servers name (E2.17), and the query parameters it declares as API keys.</summary>
public sealed class OpenApiServerHostsTests
{
    private readonly OpenApiServerHosts servers = new();

    [Fact]
    public void TheReferenceContractIsServedOnTheApiPastryHost()
    {
        var document = Contracts.Document("reference/pastry-session-har/api-pastry-har.yaml");

        Assert.Equal(["api-pastry.preprod.local"], servers.HostsOf(document));
        Assert.Equal(["subscription-key"], servers.QueryKeysOf(document));
    }

    [Fact]
    public void RootPathAndOperationServersAreReadAVariableTakingItsDefault()
    {
        var content = """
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

        Assert.Equal(["preprod.pastry.local", "paths.local", "operation.local"], servers.HostsOf(Contracts.Inline(content)));
    }

    [Theory]
    [InlineData("openapi: 3.0.3\npaths: {}\n")]
    [InlineData(": : not yaml [")]
    [InlineData("")]
    [InlineData("servers: 12\npaths: []\n")]
    public void ADocumentWithoutServersOrNotReadableGivesNoHost(string content)
    {
        Assert.Empty(servers.HostsOf(Contracts.Inline(content)));
        Assert.Empty(servers.QueryKeysOf(Contracts.Inline(content)));
    }

    [Fact]
    public void TheApiKeysDeclaredInTheQueryAreNamedTheOthersNot()
    {
        var content = """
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

        Assert.Equal(["subscription-key", "legacy_key"], servers.QueryKeysOf(Contracts.Inline(content)));
        Assert.Empty(servers.QueryKeysOf(Contracts.Inline("components: 12\n")));
    }
}
