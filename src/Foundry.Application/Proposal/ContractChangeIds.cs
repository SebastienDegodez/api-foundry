using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The identifier of the correction of a contract a person opens as she previewed it (E1.9, E1.15): the contract key and
/// the digest of the corrected text her preview showed. The entry point has both before it opens the pull request, and
/// reads the opening back by them.
/// </summary>
public sealed record ContractCorrectionId(string Contract, string Previewed)
{
    /// <summary>What the contract changes journal keeps of the subject: the contract key.</summary>
    public string Subject => Contract;
}

/// <summary>
/// The identifier of the update of an API's contract to its traffic a person opens as she previewed it (E2.10, E2.13): the
/// API and the digest of the updated text her preview showed.
/// </summary>
public sealed record ContractUpdateId(ApiIdentity Api, string Previewed)
{
    /// <summary>What the contract changes journal keeps of the subject: the API's name and version, one per line.</summary>
    public string Subject => Api.Name.Value + "\n" + Api.Version.Value;
}
