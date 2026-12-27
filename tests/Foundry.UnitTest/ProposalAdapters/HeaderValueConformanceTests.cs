using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Checks;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// An edited header against the contract (E5.5, #965): its own schema, never the one of the query parameter of the same name,
/// its name compared without its case; a parameter never judged as the header.
/// </summary>
public sealed class HeaderValueConformanceTests
{
    private const string Contract = """
        openapi: 3.0.3
        info: {title: Transfers, version: "1.0"}
        paths:
          /transfers:
            parameters:
              - {name: Region, in: header, required: true, schema: {type: string, maxLength: 2}}
            get:
              parameters:
                - {name: region, in: header, required: true, schema: {type: string, minLength: 3}}
                - {name: Region, in: query, schema: {type: string, enum: [N, S]}}
              responses: {"200": {description: ok}}
        """;

    [Theory]
    [InlineData("request.headers.Region", "east", null, "")]
    [InlineData("request.headers.Region", "N", ConformanceReason.TooShort, "3")]
    [InlineData("request.headers.Region", "", ConformanceReason.RequiredField, "")]
    [InlineData("request.parameters.Region", "N", null, "")]
    [InlineData("request.parameters.Region", "east", ConformanceReason.OutOfEnum, "N, S")]
    [InlineData("request.parameters.region", "east", null, "")]
    public void AHeaderAndAParameterOfTheSameNameAreJudgedApart(string path, string value, ConformanceReason? reason, string detail)
    {
        var delivery = new ProposedDelivery(
            new ProposedContent(
                new ProposalSubject(ApiIdentity.Of("Transfers", "1.0"), new FileStem("transfers-1.0")), new ProposedFiles([]), new CoverageReport([])),
            new SourceContract("transfers.yaml", Contract));
        var key = new ReviewItemKey(new OperationKey("GET /transfers"), new ItemName("nominal"));

        var findings = new ContractValueConformance().Judge(delivery, key, new ValueEdit(path, value));

        Assert.Equal(reason is { } broken ? new ConformanceFindings([new ConformanceFinding(broken, detail, string.Empty)]) : ConformanceFindings.None(), findings);
    }
}
