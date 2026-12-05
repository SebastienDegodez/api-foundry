using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>What the first launch of a team space records (E1.1): where its contracts are and how it is delivered to.</summary>
public sealed record TeamSetup(ContractSource Contracts, DeliveryPlan Delivery)
{
    public bool WithoutMicrocks() => Delivery.WithoutMicrocks();

    public bool RequiresGitHubApp() => Contracts.Repository.Forge == Forge.GitHub && Delivery.RequiresGitHubApp();
}
