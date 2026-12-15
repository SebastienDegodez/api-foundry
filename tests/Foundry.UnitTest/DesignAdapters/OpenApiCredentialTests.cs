using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.UnitTest.DesignAdapters;

/// <summary>
/// The credential the OpenAPI reader gives a secured operation (#626 AC-02): the header of the first scheme of its security
/// requirements, its own or else the document's; none for an anonymous call accepted, or a scheme that sends no header.
/// </summary>
public sealed class OpenApiCredentialTests
{
    private const string Schemes = """
        components:
          securitySchemes:
            bearer: {type: http, scheme: bearer}
            oauth: {type: oauth2, flows: {clientCredentials: {tokenUrl: 'https://id.example/token', scopes: {}}}}
            oidc: {type: openIdConnect, openIdConnectUrl: 'https://id.example/.well-known/openid-configuration'}
            headerKey: {type: apiKey, in: header, name: X-Api-Key}
            queryKey: {type: apiKey, in: query, name: api_key}
        """;

    [Theory]
    [InlineData("", "", null)]
    [InlineData("", "security: [{bearer: []}]", "Authorization")]
    [InlineData("security: [{oauth: []}]", "", "Authorization")]
    [InlineData("security: [{oidc: []}]", "", "Authorization")]
    [InlineData("security: [{headerKey: []}]", "", "X-Api-Key")]
    [InlineData("security: [{queryKey: []}]", "", null)]
    [InlineData("security: [{queryKey: []}, {headerKey: []}]", "", "X-Api-Key")]
    [InlineData("security: [{bearer: []}, {}]", "", null)]
    [InlineData("security: []", "security: [{bearer: []}]", null)]
    public async Task The_reader_gives_the_header_the_operation_requires(string operationSecurity, string documentSecurity, string? header)
    {
        var contract = await new OpenApiContractReader().ReadAsync(Document(operationSecurity, documentSecurity), TestContext.Current.CancellationToken);

        Assert.Equal(header, contract.Operation(new OperationKey("GET /holders"))?.Credential()?.Header);
    }

    private static ContractDocument Document(string operationSecurity, string documentSecurity) => new("holders.yaml", $$"""
        openapi: 3.0.3
        info: {title: Holders, version: "1.0"}
        {{documentSecurity}}
        paths:
          /holders:
            get:
              {{operationSecurity}}
              responses:
                "200": {description: ok}
        {{Schemes}}
        """);
}
