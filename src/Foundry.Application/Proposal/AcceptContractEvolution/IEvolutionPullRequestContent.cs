namespace Foundry.Application.Proposal;

/// <summary>Port: what the pull request of an evolution is made of, the file it changes (<see cref="IContractsOfTeamSpace"/>) and its words (<see cref="IContractEvolutionWording"/>).</summary>
public interface IEvolutionPullRequestContent : IContractsOfTeamSpace, IContractEvolutionWording;
