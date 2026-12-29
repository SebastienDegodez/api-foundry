using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The card of the agent of an API with the folders its contract was last imported from: Microcks forgets them while an import fails, and the
/// cards of the other APIs there depend on them.
/// </summary>
public sealed record FolderAgentCard(KeptAgentCard Card, ValueList<KnownFolder> Folders)
{
    public static readonly FolderAgentCard None = new(KeptAgentCard.None, []);
}
