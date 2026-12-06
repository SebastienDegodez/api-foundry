using System.Security.Cryptography;
using System.Text;
using Foundry.Application.Shared.Contract;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Prepares the pull request of a contract correction (E1.9, E1.15): Contract governance corrects the contract, after its
/// audit or to its traffic (E2.10, E2.13); its file gives the line differences and, when something is corrected, the
/// branch; the title and body are written in the team space's pull request language. Nothing is written.
/// </summary>
public sealed class ContractCorrections(ClassifyCompatibilityUseCase classify, IPullRequestLanguagesGateway languages)
{
    /// <summary>The title and body of the pull request of a correction, in a language.</summary>
    public delegate PullRequestText Words(Language language, ContractCorrectionViewModel correction, ContractCompatibilityViewModel compatibility);

    /// <summary>
    /// A contract corrected by Contract governance, its compatibility with the current one (E1.14), its file revision and
    /// its pull request text in the team space's language.
    /// </summary>
    public PreparedCorrection Prepared(TeamSpaceId teamSpaceId, ContractCorrectionViewModel correction, Words words)
    {
        var compatibility = classify.Classify(correction.Current, correction.Revised);
        return new PreparedCorrection(
            correction,
            compatibility,
            new DocumentPath(correction.Path),
            new FileRevision(correction.Current, correction.Revised),
            words(languages.Of(teamSpaceId), correction, compatibility));
    }

    /// <summary>The SHA-256 of a corrected text, in hexadecimal: what a preview shows and the pull request must still hold.</summary>
    public static string Digest(string revised) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(revised)));

    /// <summary>
    /// The digest of a prepared correction: of its corrected text and of the repository, branch and file path its pull
    /// request would target, so that a preview of the same text for another target never opens a pull request there.
    /// </summary>
    public static string Digest(PreparedCorrection prepared)
    {
        var target = prepared.Correction.Branch is { } @base
            ? @base.Repository.Forge.Identifier + "\n" + @base.Repository.Value + "\n" + @base.Branch.Value
            : string.Empty;
        return Digest(target + "\n" + prepared.Path.Value + "\n" + prepared.Correction.Revised);
    }

    /// <summary>A contract correction ready for its preview or its pull request.</summary>
    public sealed record PreparedCorrection(
        ContractCorrectionViewModel Correction,
        ContractCompatibilityViewModel Compatibility,
        DocumentPath Path,
        FileRevision Revision,
        PullRequestText Description)
    {
        /// <summary>
        /// What the checks of E1.10 read before the pull request opens: the corrected text as the contract of the delivery
        /// (OpenAPI validity, operation keys), the title and body (secrets). No APIExamples file leaves with a correction,
        /// so none is listed, and the contract is never taken for an unrecognised file. The preview shows the report; the
        /// pull request opens only on one without failure.
        /// </summary>
        public DeliveryCandidate Candidate()
        {
            var content = new ProposedContent(new ProposalSubject(Correction.Api, FileStem()), new ProposedFiles([]), new CoverageReport([]));
            return new DeliveryCandidate(new DeliveryContent(content, Description), new SourceContract(Correction.Path, Correction.Revised));
        }

        /// <summary>The file name without its folders nor its extension: <c>order-api</c>.</summary>
        private FileStem FileStem()
        {
            var name = Correction.Path[(Correction.Path.LastIndexOf('/') + 1)..];
            var extension = name.LastIndexOf('.');
            return new FileStem(extension > 0 ? name[..extension] : name);
        }
    }
}
