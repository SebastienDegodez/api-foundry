namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The identifier of one gift of an SDK repository to Foundry (PRD of the portal P4, EP-007), given by the entry point: the
/// store keeps it with the repository it names.
/// </summary>
public sealed record SdkRepositoryId(Guid Value)
{
    public string Text => Value.ToString("N");
}
