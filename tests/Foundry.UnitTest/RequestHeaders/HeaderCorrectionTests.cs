using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ExampleCorrection;

namespace Foundry.UnitTest.RequestHeaders;

/// <summary>
/// A header corrected in the review (E5.1, #965): written as the text a request sends, a list as Microcks reads it, its
/// elements separated by commas; a parameter keeps the YAML of its JSON.
/// </summary>
public sealed class HeaderCorrectionTests
{
    [Theory]
    [InlineData("request.headers.X-Tags", "a,c", "X-Tags: a,c")]
    [InlineData("request.headers.X-Tags", "[\"a\", \"c\", 7, null]", "X-Tags: a,c,7,null")]
    [InlineData("request.headers.X-Tags", "67890", "X-Tags: \"67890\"")]
    [InlineData("request.headers.X-Tags", "\"67890\"", "X-Tags: \"67890\"")]
    [InlineData("request.headers.X-Tags", "true", "X-Tags: \"true\"")]
    [InlineData("request.parameters.page", "2", "page: 2")]
    public void AHeaderIsWrittenAsTheTextItIsSentAs(string path, string value, string line)
    {
        var files = new ProposedFiles([new ProposedFile("examples/orders.examples.yaml", """
            kind: APIExamples
            operations:
              GET /orders:
                nominal:
                  request:
                    parameters:
                      page: 1
                    headers:
                      X-Tags: a,b
            """)]);

        var corrected = new YamlExampleCorrector().Corrected(
            files, new ReviewItemKey(new OperationKey("GET /orders"), new ItemName("nominal")), new Correction(path, value));

        Assert.Contains(line, Assert.Single(corrected).Content, StringComparison.Ordinal);
    }
}
