using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.Contract;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.UnitTest.ContractCompatibility;

/// <summary>
/// What a contract text is (FR-301): a text that is not an OpenAPI 3.x document, or that is beyond the bounds of the
/// shape, gives no answer, never a partial print, so it is never a proposed version.
/// </summary>
public sealed class ContractIdentitiesTests
{
    private const string ContractBeyondTheBounds = "openapi: 3.0.3\ninfo:\n  title: acme-payments\n  version: '3.0.0'\npaths: {}\n";

    [Theory]
    [InlineData("swagger: '2.0'\ninfo:\n  title: acme-payments\n  version: '3.0.0'\npaths: {}\n")]
    [InlineData(ContractBeyondTheBounds)]
    public void A_text_that_is_not_an_OpenAPI_3_document_or_beyond_the_bounds_of_the_shape_gives_no_answer(string content)
    {
        var shapes = new TooLargeShapes(new YamlContractShapes());
        shapes.Refuse(ContractBeyondTheBounds);

        Assert.Null(new ContractIdentities(shapes).Identify(content));
    }
}
