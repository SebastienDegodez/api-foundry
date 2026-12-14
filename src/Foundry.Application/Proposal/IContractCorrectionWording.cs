using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port of the words of the pull request of a contract correction in a language (E1.9, E1.21): the entry point owns the
/// message files.
/// </summary>
public interface IContractCorrectionWording
{
    /// <summary>« foundry: correct openapi.yaml after its audit ».</summary>
    string Title(Language language, string path);

    /// <summary>
    /// Each change explained finding by finding (its line, the rule's message, the rule and its version, what changed),
    /// then the findings left as they are and why, then the compatibility of the corrected contract and its suggested
    /// version (E1.14), then who asked for it.
    /// </summary>
    string Body(Language language, string author, ContractCorrectionViewModel correction, ContractCompatibilityViewModel compatibility);
}
