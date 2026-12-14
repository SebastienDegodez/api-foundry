using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port of the words of the pull request of a contract updated to its traffic in a language (E2.10, E2.13, E1.21): the
/// entry point owns the message files.
/// </summary>
public interface IContractUpdateWording
{
    /// <summary>« foundry: update order-api.yaml to its observed traffic ».</summary>
    string Title(Language language, string path);

    /// <summary>
    /// Each change explained by the divergence that calls for it (its operation and field, its rule, what changed), then the
    /// departures left as they are and why, then the compatibility of the updated contract (E1.14), then who asked for it.
    /// </summary>
    string Body(Language language, string author, ContractCorrectionViewModel correction, ContractCompatibilityViewModel compatibility);
}
