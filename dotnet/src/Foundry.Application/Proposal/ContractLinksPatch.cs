namespace Foundry.Application.Proposal;

/// <summary>The links proposed to a contract as the preview shows them, and the patched contract the download gives (E3.7).</summary>
internal sealed record ContractLinksPatch(ContractLinksPreview Preview, string Revised)
{
    /// <summary>
    /// The patched contract, when it still adds a link and its SHA-256 is the one previewed; else
    /// <see cref="ContractLinksOutdatedException"/>.
    /// </summary>
    internal string AsPreviewed(string contract, string previewed) =>
        Preview.Links.Count == 0 || Preview.Digest != previewed ? throw new ContractLinksOutdatedException(contract) : Revised;
}
