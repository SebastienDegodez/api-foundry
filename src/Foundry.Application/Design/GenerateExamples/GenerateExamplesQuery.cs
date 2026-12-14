using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Query: design the examples of a contract with the selected techniques (nominal, declared errors and one negative per
/// constraint, boundary values, equivalence partitions) and answer the draft of their proposal (E1.2, E1.5, E1.8, E1.12, E1.17),
/// taking again the AI outputs already kept (E1.7, <see cref="IExampleGapAnswers"/>).
/// </summary>
public sealed record GenerateExamplesQuery
{
    /// <summary>
    /// The selected techniques, in order; none selected means the standard ones: nominal, then the declared errors and
    /// their negatives.
    /// </summary>
    public GenerateExamplesQuery(string proposalId, TeamSpaceId teamSpaceId, ContractDocument contract, IReadOnlyList<Technique> techniques)
    {
        ProposalId = proposalId;
        TeamSpaceId = teamSpaceId;
        Contract = contract;
        Techniques = new ValueList<Technique>(techniques.Count == 0 ? Technique.Standard() : techniques);
    }

    /// <summary>No technique selected: the standard techniques.</summary>
    public GenerateExamplesQuery(string proposalId, TeamSpaceId teamSpaceId, ContractDocument contract)
        : this(proposalId, teamSpaceId, contract, [])
    {
    }

    public string ProposalId { get; }

    public TeamSpaceId TeamSpaceId { get; }

    public ContractDocument Contract { get; }

    public ValueList<Technique> Techniques { get; }
}
