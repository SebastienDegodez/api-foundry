using Foundry.Application.Proposal;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Proposal;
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
        var fixedOne = new CorrectionFinding("audit.references", "audit.references v1",
            ["#/components/schemas/`@team` [x](https://evil)"], "POST /orders`\n@ops", 24, 1, "corrected", "#/components/schemas/Address");
        var left = new CorrectionFinding("audit.naming", "audit.naming v1", ["orderId / order_id"], "GET /orders", 30, 2, "rule-not-corrected", string.Empty);
        var correction = new ContractCorrectionDraft("git:openapi.yaml", ApiIdentity.Of("Order API", "1.3"), "git", "@team.yaml", null, string.Empty, string.Empty, [fixedOne, left]);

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
        var correction = new ContractCorrectionDraft("git:openapi.yaml", ApiIdentity.Of("Order API", "v1"), "git", "openapi.yaml", null, string.Empty, string.Empty, []);

        var body = wording.Body(Language.French, "ines", correction, Compatibility("v1", string.Empty));

        Assert.Equal("Compatibilité (diff.classifier v1) : Cassant, la version `v1` n'est pas numérotée.", body.Split('\n')[2]);
    }

    // A contract with more findings than the body of a pull request holds is still previewed and corrected: what was
    // corrected is listed first, the rest is counted, never silently dropped.
    [Theory]
    [InlineData(3, 2000, 3)]
    [InlineData(2000, 3, 0)]
    [InlineData(2000, 2000, 0)]
    public void Counts_the_findings_a_pull_request_has_no_room_for(int fixedOnes, int leftOnes, int allFixedListed)
    {
        var findings = Findings(fixedOnes, "corrected").Concat(Findings(leftOnes, "rule-not-corrected")).ToList();
        var correction = new ContractCorrectionDraft("git:openapi.yaml", ApiIdentity.Of("Order API", "1.3"), "git", "openapi.yaml", null, string.Empty, string.Empty, findings);

        var body = new PullRequestBody(wording.Body(Language.English, "ines", correction, Compatibility("1.3", "2.0"))).Value;

        var lines = body.Split('\n');
        var unlisted = lines.Where(line => line.StartsWith("- and ", StringComparison.Ordinal))
            .Sum(line => int.Parse(line.Split(' ')[2], System.Globalization.NumberStyles.AllowThousands, System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(findings.Count, lines.Count(line => line.StartsWith("- Line ", StringComparison.Ordinal)) + unlisted);
        Assert.True(allFixedListed == 0 || lines.Count(line => line.Contains(": now ", StringComparison.Ordinal)) == allFixedListed);
        Assert.InRange(body.Length, PullRequestBody.Limit - 1000, PullRequestBody.Limit);
        Assert.EndsWith("Review before merge.", body, StringComparison.Ordinal);
    }

    [Fact]
    public void Says_when_the_compatibility_could_not_be_classified()
    {
        var correction = new ContractCorrectionDraft("git:openapi.yaml", ApiIdentity.Of("Order API", "1.3"), "git", "openapi.yaml", null, string.Empty, string.Empty, []);

        var body = wording.Body(Language.English, "ines", correction, new ProposedCompatibility("diff.classifier v1", "unavailable", string.Empty, string.Empty, []));

        Assert.Equal("Compatibility (diff.classifier v1): not classified, the contract could not be compared. Check its consumers before merging.", body.Split('\n')[2]);
    }

    [Fact]
    public void Titles_the_pull_request_with_the_contract_path()
    {
        Assert.Contains("openapi.yaml", wording.Title(Language.English, "openapi.yaml"), StringComparison.Ordinal);
    }

    private static IEnumerable<CorrectionFinding> Findings(int count, string outcome) => Enumerable.Range(1, count)
        .Select(line => new CorrectionFinding("audit.references", "audit.references v1", ["#/components/schemas/Adress"], "POST /orders", line, 1, outcome, "#/components/schemas/Address"));

    private static ProposedCompatibility Compatibility(string current, string suggested) =>
        new("diff.classifier v1", "breaking", current, suggested, []);
}
