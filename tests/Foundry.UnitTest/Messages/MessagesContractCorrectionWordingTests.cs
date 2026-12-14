using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;

namespace Foundry.UnitTest.Messages;

/// <summary>
/// The pull request of a contract correction never lets the contract write Markdown or an <c>@mention</c>: every text
/// read from it is code on one line.
/// </summary>
public sealed class MessagesContractCorrectionWordingTests
{
    private readonly MessagesContractCorrectionWording wording = new();

    [Fact]
    public void Writes_every_text_of_the_contract_as_code_without_its_backticks()
    {
        var fixedOne = new FindingCorrectionViewModel("audit.references", "audit.references v1",
            ["#/components/schemas/`@team` [x](https://evil)"], "POST /orders`\n@ops", 24, 1, "corrected", "#/components/schemas/Address");
        var left = new FindingCorrectionViewModel("audit.naming", "audit.naming v1", ["orderId / order_id"], "GET /orders", 30, 2, "rule-not-corrected", string.Empty);
        var correction = new ContractCorrectionViewModel("git:openapi.yaml", ApiIdentity.Of("Order API", "1.3"), "git", "@team.yaml", null, string.Empty, string.Empty, [fixedOne, left]);

        Assert.Equal(
            "API Foundry proposes this minimal patch of `@team.yaml` after its audit, asked for by ines.\n"
            + "\n"
            + "Fixed:\n"
            + "- Line 24 · Unresolved reference `#/components/schemas/@team [x](https://evil)` at `POST /orders @ops`: now `#/components/schemas/Address` (audit.references v1)\n"
            + "\n"
            + "Left as they are:\n"
            + "- Line 30 · Inconsistent naming `orderId / order_id` at 2 operations: not fixed: Foundry never fixes this rule automatically (audit.naming v1)\n"
            + "\n"
            + "Compatibility (diff.classifier v1): Breaking, version `1.3 @ops` → `2.0` suggested.\n"
            + "\n"
            + "Only these lines change: comments, $ref and x- extensions are kept. Review before merge.",
            wording.Body(Language.English, "ines", correction, Compatibility("1.3`\n@ops", "2.0")));
    }

    // E1.14: the compatibility in the team space's language, a version that is not numbered without suggestion.
    [Fact]
    public void Ends_with_the_compatibility_in_the_team_space_language()
    {
        var correction = new ContractCorrectionViewModel("git:openapi.yaml", ApiIdentity.Of("Order API", "v1"), "git", "openapi.yaml", null, string.Empty, string.Empty, []);

        var body = wording.Body(Language.French, "ines", correction, Compatibility("v1", string.Empty));

        Assert.Equal("Compatibilité (diff.classifier v1) : Cassant, la version `v1` n'est pas numérotée.", body.Split('\n')[2]);
    }

    [Fact]
    public void Says_when_the_compatibility_could_not_be_classified()
    {
        var correction = new ContractCorrectionViewModel("git:openapi.yaml", ApiIdentity.Of("Order API", "1.3"), "git", "openapi.yaml", null, string.Empty, string.Empty, []);

        var body = wording.Body(Language.English, "ines", correction, new ContractCompatibilityViewModel("diff.classifier v1", "unavailable", string.Empty, string.Empty, []));

        Assert.Equal("Compatibility (diff.classifier v1): not classified, the contract could not be compared. Check its consumers before merging.", body.Split('\n')[2]);
    }

    [Fact]
    public void Titles_the_pull_request_with_the_contract_path()
    {
        Assert.Contains("openapi.yaml", wording.Title(Language.English, "openapi.yaml"), StringComparison.Ordinal);
    }

    private static ContractCompatibilityViewModel Compatibility(string current, string suggested) =>
        new("diff.classifier v1", "breaking", current, suggested, []);
}
