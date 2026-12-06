using Foundry.Application.Proposal;
using Foundry.Application.Shared.Contract;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.Proposal.ContractCorrections;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// What the checks of E1.10 read before the pull request of a correction: the corrected text as the contract, no file,
/// the pull request text; the subject is named by the file name without folders nor extension. Port of
/// CorrectionCandidateTest.java.
/// </summary>
public sealed class CorrectionCandidateTests
{
    [Fact]
    public void The_corrected_text_is_the_contract_and_no_file_leaves()
    {
        var candidate = Prepared("contracts/order-api.yaml").Candidate();

        Assert.Empty(candidate.Files().Paths());
        Assert.Equal(["contracts/order-api.yaml", "fixed"], [candidate.Contract!.Path.Value, candidate.Contract.Content.Value]);
        Assert.Equal("foundry: fix", candidate.Content.Description.Title.Value);
        Assert.Equal("order-api", candidate.Proposed().Subject.FileStem.Value);
    }

    private static readonly string[] Paths = ["openapi.yaml", "docs/README", ".foundry", "a/v1.2.order-api.yml"];

    [Fact]
    public void A_file_name_without_extension_or_starting_with_a_dot_keeps_its_name()
    {
        Assert.Equal(
            ["openapi", "README", ".foundry", "v1.2.order-api"],
            Paths
                .Select(path => Prepared(path).Candidate().Proposed().Subject.FileStem.Value));
    }

    private static PreparedCorrection Prepared(string path)
    {
        var correction = new ContractCorrectionViewModel("git:" + path, ApiIdentity.Of("Order API", "1.3"), "git", path, null, "current", "fixed", []);
        return new PreparedCorrection(correction, null!, new DocumentPath(path), new FileRevision("current", "fixed"), new PullRequestText("foundry: fix", "body"));
    }
}
