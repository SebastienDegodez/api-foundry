using System.Text;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The delivery of an OpenAPI consolidated from traffic (E2.4, E1.10): its file <c>&lt;flow key&gt;.openapi.yaml</c>, a
/// character of the key other than a lower-case ASCII letter, a digit or <c>-</c> written <c>-</c> so that the name holds
/// in any header, and what the checks read before it leaves, the document as the contract of the delivery; no APIExamples
/// file leaves with it, so none is listed.
/// </summary>
internal sealed record TrafficContractDelivery(string Flow, string Document)
{
    internal const string Version = ProposedApiReading.Version;
    private const string Extension = ".openapi.yaml";

    /// <summary>The delivery of a contract consolidated from traffic.</summary>
    internal static TrafficContractDelivery Of(ConsolidatedContractViewModel contract) => new(contract.Flow, contract.Document);

    internal string File() => Stem() + Extension;

    internal DeliveryCandidate Candidate()
    {
        var content = new ProposedContent(
            new ProposalSubject(ApiIdentity.Of(Flow, Version), new FileStem(Stem())),
            new ProposedFiles([]),
            new CoverageReport([]));
        return new DeliveryCandidate(
            new DeliveryContent(content, new PullRequestText(File(), "OpenAPI consolidated from traffic: " + File())),
            new SourceContract(File(), Document));
    }

    private string Stem()
    {
        var stem = new StringBuilder();
        foreach (Rune character in Flow.EnumerateRunes())
        {
            stem.Append(Kept(character) ? (char)character.Value : '-');
        }

        return stem.Length == 0 ? "traffic" : stem.ToString();
    }

    private static bool Kept(Rune character) =>
        character.IsAscii && (char.IsAsciiLetterLower((char)character.Value) || char.IsAsciiDigit((char)character.Value) || character.Value == '-');
}
