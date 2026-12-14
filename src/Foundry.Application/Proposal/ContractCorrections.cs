using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.Contract;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Prepares the pull request of a contract correction (E1.9, E1.15): Contract governance corrects the contract, after its
/// audit or to its traffic (E2.10, E2.13); its file gives the line differences and, when something is corrected, the
/// branch; the title and body are written in the team space's pull request language. Nothing is written.
/// </summary>
internal static class ContractCorrections
{
    /// <summary>The title and body of the pull request of a correction, in a language.</summary>
    public delegate PullRequestText Words(Language language, ContractCorrectionViewModel correction, ContractCompatibilityViewModel compatibility);

    /// <summary>
    /// A contract corrected by Contract governance, its compatibility with the current one (E1.14), its file revision and
    /// its pull request text in the team space's language. The compatibility and the language are read by the callers'
    /// own ports, given here as functions.
    /// </summary>
    public static PreparedCorrection Prepared(TeamSpaceId teamSpaceId, ContractCorrectionViewModel correction,
        Func<string, string, ContractCompatibilityViewModel> classify, Func<TeamSpaceId, Language> languageOf, Words words)
    {
        var compatibility = classify(correction.Current, correction.Revised);
        return new PreparedCorrection(
            correction,
            compatibility,
            new DocumentPath(correction.Path),
            new FileRevision(correction.Current, correction.Revised),
            words(languageOf(teamSpaceId), correction, compatibility));
    }

    /// <summary>
    /// The digest of a prepared correction: of its corrected text and of the repository, branch and file path its pull
    /// request would target, so that a preview of the same text for another target never opens a pull request there.
    /// </summary>
    public static string Digest(PreparedCorrection prepared)
    {
        var target = prepared.Correction.Branch is { } @base
            ? @base.Repository.Forge.Identifier + "\n" + @base.Repository.Value + "\n" + @base.Branch.Value
            : string.Empty;
        return ContentDigest.Of(target + "\n" + prepared.Path.Value + "\n" + prepared.Correction.Revised).Value;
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
