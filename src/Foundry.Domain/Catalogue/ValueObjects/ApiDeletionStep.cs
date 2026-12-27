namespace Foundry.Domain.Catalogue;

/// <summary>What an administrator did of an API of the catalogue (A2.9).</summary>
public enum ApiDeletionStep
{
    /// <summary>They deleted it: Foundry shows it nowhere, whatever Microcks holds or imports.</summary>
    Deletion = 1,

    /// <summary>They restored it: Foundry shows it again, as it was.</summary>
    Restoration = 2,
}
