namespace Foundry.Application.Proposal;

/// <summary>Tells the time of a decision (E1.13): the domain reads no clock.</summary>
public interface IDecisionClock
{
    DateTimeOffset Now();
}
