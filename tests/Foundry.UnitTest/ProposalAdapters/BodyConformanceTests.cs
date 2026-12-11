using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Checks;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// The check of E1.10 that compares each body with the schema the contract gives it (#615), on real files: one finding
/// per example whose bodies the schemas refuse, listing the fields; it flags, it never fails the delivery.
/// </summary>
public sealed class BodyConformanceTests
{
    private const string ExamplesFile = "examples/claims-1.0.examples.yaml";

    private const string Contract = """
        openapi: 3.0.3
        info: {title: Claims, version: "1.0"}
        paths:
          /claims:
            post:
              requestBody:
                content:
                  application/json:
                    schema: {type: object, required: [type], properties: {type: {type: string}}}
              responses:
                "201":
                  description: created
                  content:
                    application/json:
                      schema:
                        type: object
                        required: [claimId]
                        properties:
                          claimId: {type: string}
                          items: {type: array, items: {type: object, required: [type], properties: {type: {type: string}}}}
                "404":
                  description: not found
                  content:
                    text/xml:
                      schema: {type: object, required: [code], properties: {code: {type: string}}}
          /count:
            get:
              responses:
                "200":
                  description: count
                  content:
                    application/problem+json:
                      schema: {type: integer}
          /free:
            get:
              responses:
                "200": {description: anything}
          /upload:
            put:
              requestBody:
                content:
                  multipart/form-data:
                    schema: {type: object, required: [file], properties: {file: {type: string, format: binary}}}
              responses:
                "204": {description: stored}
          /notes:
            put:
              requestBody:
                content:
                  application/vnd.note+json:
                    schema: {type: object, required: [text], properties: {text: {type: string}}}
              responses:
                "204": {description: stored}
          /odd:
            get:
              responses:
                "200":
                  description: a pattern no validator reads
                  content:
                    application/json:
                      schema: {type: string, pattern: "[unclosed"}
        """;

    private readonly ParsedDeliveryChecks checks = new();

    [Fact]
    public void EachExampleWhoseBodiesTheSchemasRefuseIsOneFindingListingItsFields()
    {
        var result = Bodies(Examples("""
              POST /claims:
                nominal:
                  request:
                    body: {}
                  response:
                    status: "201"
                    mediaType: application/json
                    body: {items: [{}]}
                conform:
                  request:
                    body: {type: water-damage}
                  response:
                    status: "201"
                    mediaType: application/json
                    body: {claimId: CLM-1}
                declared-error-404:
                  request: {}
                  response:
                    status: "404"
                    mediaType: text/xml
                    body: <error/>
              GET /count:
                nominal:
                  request: {}
                  response:
                    status: "200"
                    mediaType: application/problem+json
                    body: many
              GET /free:
                nominal:
                  request: {}
                  response:
                    status: "200"
                    mediaType: application/json
                    body: {any: thing}
            """));

        Assert.Equal(CheckOutcome.Flagged, result.Outcome());
        Assert.Equal(
            [("POST /claims nominal", "request.type, claimId, items[0].type"), ("GET /count nominal", "body")],
            result.Findings.Select(finding => (finding.Path(), finding.Detail())));
        Assert.All(result.Findings, finding => Assert.Equal(FindingReason.BodyOffContract, finding.Reason));
    }

    /// <summary>A request body is judged only when its operation takes JSON, as the response body only when it is JSON.</summary>
    [Fact]
    public void ARequestBodyIsJudgedOnlyWhenItsOperationTakesJson()
    {
        var result = Bodies(Examples("""
              PUT /upload:
                nominal:
                  request:
                    body: raw-bytes
                  response:
                    status: "204"
              PUT /notes:
                nominal:
                  request:
                    body: {}
                  response:
                    status: "204"
            """));

        Assert.Equal([("PUT /notes nominal", "request.text")], result.Findings.Select(finding => (finding.Path(), finding.Detail())));
    }

    [Fact]
    public void BodiesOffTheirSchemaLeaveTheDeliveryDeliverable()
    {
        var report = checks.Check(Candidate(Examples("""
              GET /count:
                nominal:
                  request: {}
                  response:
                    status: "200"
                    mediaType: application/problem+json
                    body: many
            """), Contract));

        Assert.True(report.Deliverable());
        Assert.Empty(report.Failed());
    }

    [Fact]
    public void WithoutContractNoBodyIsJudged()
    {
        var report = checks.Check(Candidate(Examples("""
              GET /count:
                nominal:
                  request: {}
                  response:
                    status: "200"
                    mediaType: application/json
                    body: many
            """), null));

        Assert.Equal(CheckResult.Passed(DeliveryCheck.BodiesConform), report.Results().Single(result => result.Check == DeliveryCheck.BodiesConform));
    }

    [Fact]
    public void ABodyWhoseSchemaTheValidatorCannotEvaluateIsNotJudged()
    {
        var result = Bodies(Examples("""
              GET /odd:
                nominal:
                  request: {}
                  response:
                    status: "200"
                    mediaType: application/json
                    body: 12
            """));

        Assert.Equal(CheckResult.Passed(DeliveryCheck.BodiesConform), result);
    }

    private CheckResult Bodies(string examples) =>
        checks.Check(Candidate(examples, Contract)).Results().Single(result => result.Check == DeliveryCheck.BodiesConform);

    private static string Examples(string operations) =>
        "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n  name: Claims\n  version: \"1.0\"\noperations:\n" + operations + "\n";

    private static DeliveryCandidate Candidate(string examples, string? contract) =>
        new(new DeliveryContent(
                new ProposedContent(
                    new ProposalSubject(ApiIdentity.Of("Claims", "1.0"), new FileStem("claims-1.0")),
                    new ProposedFiles([new ProposedFile(ExamplesFile, examples)]),
                    new CoverageReport([])),
                new PullRequestText("title", "")),
            contract is null ? null : new SourceContract("claims-1.0.yaml", contract));
}
