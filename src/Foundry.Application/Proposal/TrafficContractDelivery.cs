using System.Text;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The delivery of an OpenAPI consolidated from traffic (E2.4, E1.10): its file <c>&lt;flow key&gt;.openapi.yaml</c>, a
/// character of the key other than a lower-case ASCII letter, a digit or <c>-</c> written <c>-</c> so that the name holds
/// in any header, and what the checks read before it leaves, the document as the contract of the delivery; no APIExamples
/// file leaves with it, so none is listed.
/// </summary>
internal sealed record TrafficContractDelivery(ConsolidatedContractViewModel Contract)
{
    internal const string Version = "0.1.0";
    private const string Extension = ".openapi.yaml";

    internal string File() => Stem() + Extension;

    internal DeliveryCandidate Candidate()
    {
        var content = new ProposedContent(
            new ProposalSubject(ApiIdentity.Of(Contract.Flow, Version), new FileStem(Stem())),
            new ProposedFiles([]),
            new CoverageReport([]));
        return new DeliveryCandidate(
            new DeliveryContent(content, new PullRequestText(File(), "OpenAPI consolidated from traffic: " + File())),
            new SourceContract(File(), Contract.Document));
    }

    private string Stem()
    {
        var stem = new StringBuilder();
        foreach (Rune character in Contract.Flow.EnumerateRunes())
        {
            stem.Append(Kept(character) ? (char)character.Value : '-');
        }

        return stem.Length == 0 ? "traffic" : stem.ToString();
    }

    private static bool Kept(Rune character) =>
        character.IsAscii && (char.IsAsciiLetterLower((char)character.Value) || char.IsAsciiDigit((char)character.Value) || character.Value == '-');
}
