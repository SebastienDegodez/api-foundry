using Foundry.Application.Design.Published;

namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// Stands in, in Contract governance, for Test design's DivergenceNotFoundException. Refusal: the team space sees no
/// divergence of that API (§11 Isolation): another team's API answers the same. The adapter that reads the departures
/// through Test design translates its refusal into this one, so that Contract governance catches only its own. Its message
/// is the reason code.
/// </summary>
public sealed class ContractDeparturesNotFoundException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "DivergenceNotFound";

    public ContractDeparturesNotFoundException(string api)
        : base(Reason) => Api = api;

    public ContractDeparturesNotFoundException(string api, Exception cause)
        : base(Reason, cause) => Api = api;

    /// <summary>The API asked.</summary>
    public string Api { get; }
}
