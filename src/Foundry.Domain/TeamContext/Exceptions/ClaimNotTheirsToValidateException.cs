namespace Foundry.Domain.TeamContext;

/// <summary>Refusal: this person, who does not answer as an administrator of the instance, may not validate this claim (A4.6, A4.7, A4.8).</summary>
public sealed class ClaimNotTheirsToValidateException(ClaimObstacle obstacle) : Exception(obstacle.ToString())
{
    /// <summary>What stops them; its name is the reason code of the refusal, from which the entry point picks the message.</summary>
    public ClaimObstacle Obstacle { get; } = obstacle;
}
