namespace Foundry.Domain.Proposal;

/// <summary>Whether every call the traffic showed carries a field (<see cref="Required"/>) or only some (<see cref="Optional"/>).</summary>
public enum FieldPresence
{
    Optional,
    Required,
}
