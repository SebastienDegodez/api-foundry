using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using Foundry.IntegrationTest.Cli;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// #626 AC-08: the APIMetadata file <c>foundry generate</c> writes makes each generated example reachable in the real
/// Microcks of the run. The contract Contract Quotes 1.0, the examples and the metadata the command line wrote are
/// imported, then the mock is called: each example by its own request, an unknown identifier (404 for any one, through the
/// FALLBACK and JS dispatchers), a request without a token (401, JS) and one without its required query parameter (400, JS).
/// The 403 the contract declares next to its 401 is not generated: no request of the contract tells it apart. JS
/// dispatchers need Microcks' JVM image, the one of the run.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed partial class MicrocksDispatchersTests(SharedInfrastructure infrastructure) : IDisposable, IClassFixture<StartedContainers>
{
    private static readonly HttpClient Http = new();

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-dispatchers-microcks-").FullName;

    [Fact]
    public async Task Each_generated_example_answers_its_own_request_in_the_Microcks_mock()
    {
        var token = TestContext.Current.CancellationToken;
        var contract = Path.Combine(directory, "contract-quotes-1.0.yaml");
        File.Copy(TeamSpaces.Contract("contract-quotes-1.0"), contract);
        var output = Path.Combine(directory, "build");
        var run = await CliRun.Of(
            "generate", "--contract", contract, "--team-space", TeamSpaces.Karim(directory), "--output-directory", output,
            "--technique", "nominal", "--technique", "declared-error", "--technique", "boundary-values");
        Assert.True(run.ExitCode == 0, run.Described);
        infrastructure.Microcks.ImportAsMainArtifact(contract);
        infrastructure.Microcks.ImportAsSecondaryArtifact(Path.Combine(output, "examples", "contract-quotes-1.0.examples.yaml"));
        infrastructure.Microcks.ImportAsSecondaryArtifact(Path.Combine(output, "examples", "contract-quotes-1.0.metadata.yaml"));
        var mock = infrastructure.Microcks.GetRestMockEndpoint("Contract Quotes", "1.0").ToString().TrimEnd('/');

        // FALLBACK over URI_PARTS: the known identifier, its own 404 and any other identifier.
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(Get($"{mock}/contracts/contractId-1"), token));
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(Get($"{mock}/contracts/unknown-contractId-404"), token));
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(Get($"{mock}/contracts/C-999"), token));

        // JS: no token first, then the known identifier, then the fallback for any other one.
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(Get($"{mock}/holders/holderId-1"), token));
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(Get($"{mock}/holders/unknown-holderId-401"), token));
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(Authorized(Get($"{mock}/holders/holderId-1")), token));
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(Authorized(Get($"{mock}/holders/unknown-holderId-404")), token));
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(Authorized(Get($"{mock}/holders/H-999")), token));

        // JS: the required query parameter left out reaches the validation error, any value of it the nominal.
        Assert.Equal(HttpStatusCode.BadRequest, await StatusAsync(Get($"{mock}/contracts"), token));
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(Get($"{mock}/contracts?holderId=H-001"), token));
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(Get($"{mock}/contracts?holderId=H-999"), token));

        // JSON_BODY: each bound of the amount, and the nominal for any other amount.
        foreach (var amount in new[] { "0", "10000", "5000" })
        {
            Assert.Equal(HttpStatusCode.OK, await StatusAsync(Post($"{mock}/contracts/quotes", "{\"contractId\":\"C-001\",\"amount\":" + amount + "}"), token));
        }

        // No metadata: Microcks infers URI_PARTS for the ranks, each bound and the nominal answer.
        foreach (var rank in new[] { "1", "99" })
        {
            Assert.Equal(HttpStatusCode.OK, await StatusAsync(Get($"{mock}/ranks/{rank}"), token));
        }
    }

    [Fact]
    public async Task The_JS_dispatcher_routes_on_the_body_each_negative_and_the_nominal()
    {
        var token = TestContext.Current.CancellationToken;
        var contract = Path.Combine(directory, "contract-renewals-1.0.yaml");
        File.WriteAllText(contract, Renewals);
        var output = Path.Combine(directory, "build");
        var run = await CliRun.Of("generate", "--contract", contract, "--team-space", TeamSpaces.Karim(directory), "--output-directory", output);
        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Contains("POST /renewals : JS", run.Output, StringComparison.Ordinal);
        infrastructure.Microcks.ImportAsMainArtifact(contract);
        infrastructure.Microcks.ImportAsSecondaryArtifact(Path.Combine(output, "examples", "contract-renewals-1.0.examples.yaml"));
        infrastructure.Microcks.ImportAsSecondaryArtifact(Path.Combine(output, "examples", "contract-renewals-1.0.metadata.yaml"));
        var renewals = infrastructure.Microcks.GetRestMockEndpoint("Contract Renewals", "1.0").ToString().TrimEnd('/') + "/renewals";

        Assert.Equal(HttpStatusCode.OK, await StatusAsync(Post(renewals, "{\"contractId\":\"C-001\"}"), token));
        Assert.Equal(HttpStatusCode.BadRequest, await StatusAsync(Post(renewals, "{}"), token));
        Assert.Equal(HttpStatusCode.BadRequest, await StatusAsync(Post(renewals, "{\"contractId\":12345}"), token));
        Assert.Equal(HttpStatusCode.BadRequest, await StatusAsync(Post(renewals, "\"not-an-object\""), token));
    }

    [Fact]
    public async Task A_decimal_bound_of_the_body_answers_its_own_request_in_the_Microcks_mock()
    {
        // The bounds keep their scale (0.00, 1000.00): Jackson reads 1000.00 back as "1000.0" and JS as "1000".
        var token = TestContext.Current.CancellationToken;
        var contract = Path.Combine(directory, "contract-premiums-1.0.yaml");
        File.WriteAllText(contract, Premiums);
        var output = Path.Combine(directory, "build");
        var run = await CliRun.Of(
            "generate", "--contract", contract, "--team-space", TeamSpaces.Karim(directory), "--output-directory", output,
            "--technique", "nominal", "--technique", "boundary-values");
        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Contains("POST /premiums : JS", run.Output, StringComparison.Ordinal);
        infrastructure.Microcks.ImportAsMainArtifact(contract);
        infrastructure.Microcks.ImportAsSecondaryArtifact(Path.Combine(output, "examples", "contract-premiums-1.0.examples.yaml"));
        infrastructure.Microcks.ImportAsSecondaryArtifact(Path.Combine(output, "examples", "contract-premiums-1.0.metadata.yaml"));
        var premiums = infrastructure.Microcks.GetRestMockEndpoint("Contract Premiums", "1.0").ToString().TrimEnd('/') + "/premiums";

        foreach (var (amount, status) in new[] { ("1000.00", HttpStatusCode.BadRequest), ("-0.01", HttpStatusCode.BadRequest), ("0.00", HttpStatusCode.OK), ("500", HttpStatusCode.OK) })
        {
            Assert.Equal(status, await StatusAsync(Post(premiums, "{\"amount\":" + amount + "}"), token));
        }
    }

    [Fact]
    public async Task Each_problem_details_error_answers_its_own_request_in_the_Microcks_mock_in_its_media_type()
    {
        // #625 with #626: the errors without schema of their own get a Problem Details body, in application/problem+json
        // when the response declares several media types (the request then asks for it by Accept), and the dispatcher
        // deduced from the requests still reaches each of them, whatever Accept the request sends.
        var token = TestContext.Current.CancellationToken;
        var contract = Path.Combine(directory, "customer-errors-1.0.yaml");
        File.Copy(TeamSpaces.Contract("customer-errors-1.0"), contract);
        var output = Path.Combine(directory, "build");
        var run = await CliRun.Of("generate", "--contract", contract, "--team-space", TeamSpaces.Karim(directory), "--output-directory", output);
        Assert.True(run.ExitCode == 0, run.Described);
        infrastructure.Microcks.ImportAsMainArtifact(contract);
        infrastructure.Microcks.ImportAsSecondaryArtifact(Path.Combine(output, "examples", "customer-errors-1.0.examples.yaml"));
        infrastructure.Microcks.ImportAsSecondaryArtifact(Path.Combine(output, "examples", "customer-errors-1.0.metadata.yaml"));
        var mock = infrastructure.Microcks.GetRestMockEndpoint("Customer Errors", "1.0").ToString().TrimEnd('/');

        Assert.Equal((HttpStatusCode.Unauthorized, "application/json"), await AnswerAsync(Get($"{mock}/customers/by-siren/unknown-siren-401"), token));
        Assert.Equal((HttpStatusCode.NotFound, ProblemJson), await AnswerAsync(Authorized(Get($"{mock}/customers/by-siren/unknown-siren-404")), token));
        Assert.Equal(HttpStatusCode.OK, (await AnswerAsync(Authorized(Get($"{mock}/customers/by-siren/552100554")), token)).Status);

        Assert.Equal((HttpStatusCode.Forbidden, ProblemJson), await AnswerAsync(Accepting(Get($"{mock}/customers/CUST-1001?view=summary")), token));
        // Microcks serves the negative that leaves a required parameter out as application/octet-stream, whatever its
        // example declares (as for Contract Quotes above): only its status is checked.
        Assert.Equal(HttpStatusCode.BadRequest, await StatusAsync(Authorized(Get($"{mock}/customers/CUST-1001-2")), token));
        Assert.Equal((HttpStatusCode.NotFound, ProblemJson), await AnswerAsync(Accepting(Authorized(Get($"{mock}/customers/unknown-customerId-404?view=summary"))), token));
        // Accept negotiates the media type, it never picks the example: any unknown identifier gets the 404 without it too.
        Assert.Equal((HttpStatusCode.NotFound, ProblemJson), await AnswerAsync(Authorized(Get($"{mock}/customers/CUST-9999?view=summary")), token));
        Assert.Equal(HttpStatusCode.OK, (await AnswerAsync(Authorized(Get($"{mock}/customers/CUST-1001?view=summary")), token)).Status);

        Assert.Equal((HttpStatusCode.NotFound, "application/json"), await AnswerAsync(new HttpRequestMessage(HttpMethod.Post, $"{mock}/customers/unknown-customerId-404/contracts"), token));
    }

    [Fact]
    public async Task Each_state_of_a_claim_answers_its_own_identifier_in_the_Microcks_mock()
    {
        // #986: the path imposes a pattern on claimId and the contract gives the claim an example response.
        var token = TestContext.Current.CancellationToken;
        var contract = Path.Combine(directory, "claims-api-1.0.yaml");
        File.Copy(TeamSpaces.Contract("claims-api-1.0-with-examples"), contract);
        var output = Path.Combine(directory, "build");
        var run = await CliRun.Of(
            "generate", "--contract", contract, "--team-space", TeamSpaces.Karim(directory), "--output-directory", output,
            "--technique", "nominal", "--technique", "declared-error", "--technique", "state-transitions");
        Assert.True(run.ExitCode == 0, run.Described);
        var examples = Path.Combine(output, "examples", "claims-api-1.0.examples.yaml");
        infrastructure.Microcks.ImportAsMainArtifact(contract);
        infrastructure.Microcks.ImportAsSecondaryArtifact(examples);
        infrastructure.Microcks.ImportAsSecondaryArtifact(Path.Combine(output, "examples", "claims-api-1.0.metadata.yaml"));
        var mock = infrastructure.Microcks.GetRestMockEndpoint("Claims API", "1.0").ToString().TrimEnd('/');

        var claims = StateOfAClaim().Matches(await File.ReadAllTextAsync(examples, token)).ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value);
        Assert.Equal(["declared", "paid", "refused"], claims.Keys.Order(StringComparer.Ordinal));
        foreach (var (state, claim) in claims)
        {
            using var response = await Http.GetAsync($"{mock}/claims/{claim}", token);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = (await response.Content.ReadAsStringAsync(token)).Replace(" ", string.Empty, StringComparison.Ordinal);
            Assert.Contains("\"status\":\"" + state + "\"", body, StringComparison.Ordinal);
            Assert.Contains("\"id\":\"" + claim + "\"", body, StringComparison.Ordinal);
        }

        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(Get($"{mock}/claims/CL-999999"), token));
    }

    [GeneratedRegex(@"state\.transitions status (\w+):\s+request:\s+parameters:\s+claimId: (CL-[0-9]{1,6})\s")]
    private static partial Regex StateOfAClaim();

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private const string ProblemJson = "application/problem+json";

    /// <summary>A body of one decimal amount between two bounds written with two decimals, 200 or 400.</summary>
    private const string Premiums = """
        openapi: 3.0.3
        info: {title: Contract Premiums, version: "1.0"}
        paths:
          /premiums:
            post:
              requestBody:
                required: true
                content:
                  application/json:
                    schema: {type: object, required: [amount], properties: {amount: {type: number, minimum: 0.00, maximum: 999.99}}}
              responses:
                "200": {description: priced, content: {application/json: {schema: {type: object, properties: {premium: {type: number}}}}}}
                "400": {description: invalid, content: {application/problem+json: {schema: {type: object, properties: {title: {type: string}}}}}}
        """;

    /// <summary>A body of one required text, 200 or 400: the negatives of the generation vary the body only.</summary>
    private const string Renewals = """
        openapi: 3.0.3
        info: {title: Contract Renewals, version: "1.0"}
        paths:
          /renewals:
            post:
              requestBody:
                required: true
                content:
                  application/json:
                    schema: {type: object, required: [contractId], properties: {contractId: {type: string}}}
              responses:
                "200": {description: renewed, content: {application/json: {schema: {type: object, properties: {renewed: {type: boolean}}}}}}
                "400": {description: invalid, content: {application/problem+json: {schema: {type: object, properties: {title: {type: string}}}}}}
        """;

    private static HttpRequestMessage Get(string url) => new(HttpMethod.Get, url);

    private static HttpRequestMessage Post(string url, string body) =>
        new(HttpMethod.Post, url) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static HttpRequestMessage Authorized(HttpRequestMessage request)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "any-token");
        return request;
    }

    private static HttpRequestMessage Accepting(HttpRequestMessage request)
    {
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(ProblemJson));
        return request;
    }

    private static async Task<(HttpStatusCode Status, string? MediaType)> AnswerAsync(HttpRequestMessage request, CancellationToken token)
    {
        using (request)
        {
            using var response = await Http.SendAsync(request, token);
            return (response.StatusCode, response.Content.Headers.ContentType?.MediaType);
        }
    }

    private static async Task<HttpStatusCode> StatusAsync(HttpRequestMessage request, CancellationToken token)
    {
        using (request)
        {
            using var response = await Http.SendAsync(request, token);
            return response.StatusCode;
        }
    }
}
