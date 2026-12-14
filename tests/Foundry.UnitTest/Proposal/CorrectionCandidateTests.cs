using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Contract;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.Proposal.ContractCorrections;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// What the checks of E1.10 read before the pull request of a correction: the corrected text as the contract, no file,
/// the pull request text; the subject is named by the file name without folders nor extension.
/// </summary>
public sealed class CorrectionCandidateTests
{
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
