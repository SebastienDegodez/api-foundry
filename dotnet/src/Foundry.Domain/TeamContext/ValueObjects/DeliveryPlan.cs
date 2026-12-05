namespace Foundry.Domain.TeamContext;

/// <summary>How a team space receives what Foundry generates and where its Microcks is, when it has one (E1.1).</summary>
public sealed record DeliveryPlan(DeliveryChannel Channel, MicrocksLink? Microcks)
{
    public bool WithoutMicrocks() => Microcks is null;

    public bool RequiresGitHubApp() => Channel.RequiresGitHubApp;
}
