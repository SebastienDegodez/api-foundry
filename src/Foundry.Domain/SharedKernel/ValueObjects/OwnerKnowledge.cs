namespace Foundry.Domain.SharedKernel;

/// <summary>
/// Whether Foundry knows who owns an API (API ownership rule, §11 Isolation): known when every importer that may
/// import it still names what it imported; unknown when an importer of a repository bound to a team has lost that link
/// (its last import failed), so that the API is neither its team's nor without owner until it imports again. Shared kernel.
/// </summary>
public enum OwnerKnowledge
{
    Known,
    Unknown,
}
