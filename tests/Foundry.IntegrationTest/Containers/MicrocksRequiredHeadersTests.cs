using System.Net;
using System.Text;
using Foundry.IntegrationTest.Cli;
using Microcks.Testcontainers;
using Microcks.Testcontainers.Model;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// #965 AC-06: with the APIMetadata file <c>foundry generate</c> writes, the real Microcks of the run serves the negative
/// example when a required header is missing and the nominal one when it is present, whatever its value and its case,
/// including when the operation also routes on its token, its path, its query and its body.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class MicrocksRequiredHeadersTests(SharedInfrastructure infrastructure) : IDisposable, IClassFixture<StartedContainers>
{
    private static readonly HttpClient Http = new();

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-headers-microcks-").FullName;

    [Fact]
    public async Task The_mock_answers_a_missing_required_header_with_the_validation_error()
    {
        var contract = Path.Combine(directory, "required-headers-1.0.yaml");
        await File.WriteAllTextAsync(contract, Contract, TestContext.Current.CancellationToken);
        var output = Path.Combine(directory, "build");
        var run = await CliRun.Of("generate", "--contract", contract, "--team-space", TeamSpaces.Karim(directory), "--output-directory", output);
        Assert.True(run.ExitCode == 0, run.Described);
        infrastructure.Microcks.ImportAsMainArtifact(contract);
        infrastructure.Microcks.ImportAsSecondaryArtifact(Path.Combine(output, "examples", "required-headers-1.0.examples.yaml"));
        infrastructure.Microcks.ImportAsSecondaryArtifact(Path.Combine(output, "examples", "required-headers-1.0.metadata.yaml"));
        var mock = infrastructure.Microcks.GetRestMockEndpoint("Required Headers", "1.0").ToString().TrimEnd('/');

        // The header alone, its name in the case of the contract, in another one, then absent.
        await AnswersAsync(HttpStatusCode.Created, HttpMethod.Post, $"{mock}/payments", null, "Idempotency-Key: any");
        await AnswersAsync(HttpStatusCode.Created, HttpMethod.Post, $"{mock}/payments", null, "idempotency-key: any");
        await AnswersAsync(HttpStatusCode.Created, HttpMethod.Post, $"{mock}/payments", null, "IDEMPOTENCY-KEY: any");
        await AnswersAsync(HttpStatusCode.BadRequest, HttpMethod.Post, $"{mock}/payments", null);
        await AnswersAsync(HttpStatusCode.OK, HttpMethod.Get, $"{mock}/balances", null, "X-Tenant: acme");
        await AnswersAsync(HttpStatusCode.OK, HttpMethod.Get, $"{mock}/balances", null, "x-tenant: acme");
        await AnswersAsync(HttpStatusCode.BadRequest, HttpMethod.Get, $"{mock}/balances", null);

        // With a path parameter and its 404: the missing header first, whatever the identifier.
        await AnswersAsync(HttpStatusCode.OK, HttpMethod.Get, $"{mock}/payments/paymentId-1", null, "X-Tenant: acme");
        await AnswersAsync(HttpStatusCode.UnprocessableEntity, HttpMethod.Get, $"{mock}/payments/paymentId-1", null);
        await AnswersAsync(HttpStatusCode.UnprocessableEntity, HttpMethod.Get, $"{mock}/payments/P-999", null);
        await AnswersAsync(HttpStatusCode.NotFound, HttpMethod.Get, $"{mock}/payments/P-999", null, "X-Tenant: acme");

        // With a token, a query parameter and a body: each one missing reaches its own error.
        const string Body = "{\"reference\":\"M-1\"}";
        const string Token = "Authorization: Bearer any";
        const string Key = "Idempotency-Key: any";
        await AnswersAsync(HttpStatusCode.OK, HttpMethod.Put, $"{mock}/mandates?dryRun=false", Body, Token, Key);
        await AnswersAsync(HttpStatusCode.Unauthorized, HttpMethod.Put, $"{mock}/mandates?dryRun=false", Body, Key);
        await AnswersAsync(HttpStatusCode.BadRequest, HttpMethod.Put, $"{mock}/mandates?dryRun=false", Body, Token);
        await AnswersAsync(HttpStatusCode.BadRequest, HttpMethod.Put, $"{mock}/mandates", Body, Token, Key);
        await AnswersAsync(HttpStatusCode.BadRequest, HttpMethod.Put, $"{mock}/mandates?dryRun=false", "{}", Token, Key);

        // The conformance test of Microcks sends the headers of the examples: an implementation that requires one, here the
        // mock itself, answers each nominal example as it says. The mock serves the negatives as application/octet-stream,
        // whatever their example declares (as in MicrocksDispatchersTests): they are not judged here.
        var conformance = await infrastructure.Microcks.TestEndpointAsync(
            new TestRequest
            {
                ServiceId = "Required Headers:1.0",
                RunnerType = TestRunnerType.OPEN_API_SCHEMA,
                TestEndpoint = "http://localhost:8080/rest/Required+Headers/1.0",
                FilteredOperations = ["POST /payments", "GET /balances"],
                Timeout = TimeSpan.FromSeconds(5),
            },
            TestContext.Current.CancellationToken);
        var nominals = conformance.TestCaseResults.SelectMany(result => result.TestStepResults.Where(step => step.RequestName == "nominal")).ToList();
        Assert.Equal(2, nominals.Count);
        Assert.All(nominals, step => Assert.True(step.Success, step.Message));
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private static async Task AnswersAsync(HttpStatusCode status, HttpMethod method, string url, string? body, params string[] headers)
    {
        using var request = new HttpRequestMessage(method, url);
        request.Content = body is null ? null : new StringContent(body, Encoding.UTF8, "application/json");
        foreach (var header in headers.Select(header => header.Split(": ", 2)))
        {
            Assert.True(request.Headers.TryAddWithoutValidation(header[0], header[1]));
        }

        using var response = await Http.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.True(status == response.StatusCode, $"{method} {url} [{string.Join(", ", headers)}]: {(int)response.StatusCode}, expected {(int)status}");
    }

    private const string Contract = """
        openapi: 3.0.3
        info: {title: Required Headers, version: "1.0"}
        paths:
          /payments:
            post:
              parameters: [{name: Idempotency-Key, in: header, required: true, schema: {type: string, format: uuid}}]
              responses:
                "201": {description: created, content: {application/json: {schema: {type: object, properties: {done: {type: boolean, example: true}}}}}}
                "400": {description: invalid}
          /balances:
            get:
              parameters: [{name: x-tenant, in: header, required: true, schema: {type: string}, example: acme-bank}]
              responses:
                "200": {description: ok, content: {application/json: {schema: {type: object, properties: {done: {type: boolean, example: true}}}}}}
                "400": {description: invalid}
          /payments/{paymentId}:
            parameters:
              - {name: paymentId, in: path, required: true, schema: {type: string}}
              - {name: X-Tenant, in: header, required: true, schema: {type: string}, example: acme-bank}
            get:
              responses:
                "200": {description: ok, content: {application/json: {schema: {type: object, properties: {done: {type: boolean, example: true}}}}}}
                "404": {description: unknown}
                "422": {description: invalid}
          /mandates:
            put:
              security: [{bearer: []}]
              parameters:
                - {name: Idempotency-Key, in: header, required: true, schema: {type: string, format: uuid}}
                - {name: dryRun, in: query, required: true, schema: {type: boolean}, example: false}
              requestBody:
                content:
                  application/json:
                    schema: {type: object, required: [reference], properties: {reference: {type: string, example: M-1}}}
              responses:
                "200": {description: ok, content: {application/json: {schema: {type: object, properties: {done: {type: boolean, example: true}}}}}}
                "400": {description: invalid}
                "401": {description: no token}
        components:
          securitySchemes:
            bearer: {type: http, scheme: bearer}
        """;
}
