using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;

namespace Foundry.Application.ContractScores;

/// <summary>Port: what a contract declares that its score judges, read in its text by a parser, never by an AI.</summary>
public interface IContractReadingsGateway
{
    /// <summary>What the text of this OpenAPI contract declares; none when it cannot be read. A stop is heard between two contents of a long contract.</summary>
    ContractToScore? Read(string content, CancellationToken cancellationToken);

    /// <summary>Why the text of a contract that was not read cannot be.</summary>
    ContractFlaw Flaw(string content);
}
