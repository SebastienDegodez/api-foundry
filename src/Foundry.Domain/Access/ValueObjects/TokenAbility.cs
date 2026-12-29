namespace Foundry.Domain.Access;

/// <summary>What a personal token lets its bearer do (A6.1), from the weakest to the strongest: each one holds the ones before it.</summary>
public enum TokenAbility
{
    /// <summary>Reads what the person may read.</summary>
    Reading = 1,

    /// <summary>Also generates examples, which wait for a review.</summary>
    Generation = 2,

    /// <summary>Also reviews them, approves them and opens the pull requests.</summary>
    Proposal = 3,

    /// <summary>Also administers its team space, when the person does: discouraged, and allowed by no instance until an administrator decides it.</summary>
    Administration = 4,
}
