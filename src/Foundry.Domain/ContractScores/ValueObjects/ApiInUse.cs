namespace Foundry.Domain.ContractScores;

/// <summary>What Foundry and Microcks hold for an API beside its contract: its operations with an example, and whether a team owns it.</summary>
public sealed record ApiInUse(ExemplifiedOperations Operations, bool Owned)
{
    /// <summary>The owner as a share: one team to know, known or not.</summary>
    internal Share Owner() => new(Owned ? 1 : 0, 1);
}

/// <summary>
/// The operations of an API with an example: those the mock answers, whoever wrote the example, and those with an example a person
/// reviewed, delivered and imported in Microcks.
/// </summary>
public sealed record ExemplifiedOperations(Share Mocked, Share Reviewed);
