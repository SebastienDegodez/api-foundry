namespace Foundry.Domain.Access;

/// <summary>Refusal: a right to administer is given to an agent for a day at least and <see cref="AgentAdministration.MostDays"/> days at most (A6.8).</summary>
public sealed class AgentAdministrationTooLongException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "AgentAdministrationTooLong";
}
