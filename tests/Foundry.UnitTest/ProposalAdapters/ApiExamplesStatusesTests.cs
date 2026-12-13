using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// The status of the response of each delivered example, read from the APIExamples files of the delivery (FR-104): the
/// status of <c>operations.&lt;operation&gt;.&lt;example&gt;.response.status</c>; none for an example without one, a file that is
/// no APIExamples file or that cannot be read; the first file that gives one to an example decides.
/// </summary>
public sealed class ApiExamplesStatusesTests
{
    private const string Examples = """
        apiVersion: mocks.microcks.io/v1alpha1
        kind: APIExamples
        operations:
          POST /refunds:
            montant-superieur-au-paiement:
              response:
                status: 422
            remboursement-total:
              response:
                status: " 201 "
            sans-statut:
              response:
                body: {}
            statut-vide:
              response:
                status: " "
            sans-reponse: {}
            pas-un-exemple: texte
          GET /refunds: texte
        """;

    [Theory]
    [InlineData("montant-superieur-au-paiement", "422")]
    [InlineData("remboursement-total", "201")]
    [InlineData("sans-statut", null)]
    [InlineData("statut-vide", null)]
    [InlineData("sans-reponse", null)]
    [InlineData("pas-un-exemple", null)]
    [InlineData("absent", null)]
    public void TheStatusOfEachExampleIsTheOneItsResponseDeclares(string example, string? status)
    {
        var statuses = new ApiExamplesStatuses().Of(new ProposedFiles([new ProposedFile("apis/acme-payments.examples.yaml", Examples)]));

        Assert.Equal(status, StatusOf(statuses, example));
    }

    [Fact]
    public void TheFirstFileThatGivesAStatusDecidesAndAFileThatIsNoApiExamplesFileGivesNone()
    {
        var statuses = new ApiExamplesStatuses().Of(new ProposedFiles([
            new ProposedFile("apis/acme-payments.yaml", Examples.Replace("422", "500", StringComparison.Ordinal)),
            new ProposedFile("apis/acme-payments.ai-examples.yaml", "operations: ["),
            new ProposedFile("apis/acme-payments.examples.yaml", Examples),
            new ProposedFile("apis/acme-payments.examples.yml", Examples.Replace("422", "409", StringComparison.Ordinal)),
        ]));

        Assert.Equal("422", StatusOf(statuses, "montant-superieur-au-paiement"));
    }

    [Fact]
    public void ADeliveryWithoutFileGivesNoStatus()
    {
        Assert.Null(StatusOf(new ApiExamplesStatuses().Of(new ProposedFiles([])), "montant-superieur-au-paiement"));
        Assert.Throws<ArgumentNullException>("files", () => new ApiExamplesStatuses().Of(null!));
    }

    private static string? StatusOf(ExampleStatuses statuses, string example) =>
        statuses.Answered(new DeliveredExample(
            new ExampleSubject(ApiIdentity.Of("acme-payments", "2.3.0"), new ReviewItemKey(new OperationKey("POST /refunds"), new ItemName(example))),
            new ExampleReview(new ExampleProduction("nominal", new ValueOrigins([])), new Reviewer("Inès Garnier")))).Review.Production.Status;
}
