using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.UnitTest.PartnerMocks;

/// <summary>
/// A group of operations excuses a name in a type of the mock (FR-604, FR-607) only when the company reads it: one that names a team
/// is left out of its page, so a type that cites this team keeps no name either.
/// </summary>
public sealed class PartnerMockGroupTest
{
    private const string Contract = """
        openapi: 3.0.3
        info: {title: acme-payments, version: 2.3.0}
        paths:
          /refunds:
            get:
              responses:
                "200": {description: d, content: {application/json: {schema: {$ref: "#/components/schemas/LedgerEntry"}}}}
        components:
          schemas:
            LedgerEntry: {type: object, properties: {amount: {type: integer}}}
        """;

    [Theory]
    [InlineData(null)]
    [InlineData("ledger")]
    [InlineData("ledger entries")]
    public void A_group_that_names_a_team_excuses_no_type(string? group)
    {
        Assert.DoesNotContain("LedgerEntry", Written(group, "ledger"), StringComparison.Ordinal);
        Assert.Contains("LedgerEntry", Written(group, "billing"), StringComparison.Ordinal);
    }

    private static string Written(string? group, string team)
    {
        var described = new CatalogueOperationDescription([new CatalogueOperation("GET /refunds", null, group, [])]);
        var open = new MaskedDescription(described, ApiExamples.Of([]), Domain.Catalogue.PartnerMasks.None);
        var mock = new OpenMock(ApiIdentity.Of("acme-payments", "2.3.0"), Contract, open, new OpenExamples(PartnerExamples.Of([]), []));
        var view = PartnerCatalogue.Of(new PartnerCompanyId("lumen-bank"), []);
        return mock.WrittenFor(view, KnownNames.Of(InternalCatalogue.Of([], default), [team], PartnerCompanies.None), new YamlPartnerMockContracts())!.Contract;
    }
}
