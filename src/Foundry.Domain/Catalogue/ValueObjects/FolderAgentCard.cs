using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The card of the agent of an API with the names of the other APIs whose contract is in the same folder: nothing says which of them <c>agent-card.json</c>
/// alone is the card of.
/// </summary>
public sealed record FolderAgentCard(KeptAgentCard Card, ValueList<ApiName> SharedWith)
{
    public static readonly FolderAgentCard None = Alone(KeptAgentCard.None);

    /// <summary>The card of an API whose contract is the only one of its folder.</summary>
    public static FolderAgentCard Alone(KeptAgentCard card) => new(card, []);

    /// <summary>How the card is named beside this contract, now that these APIs share the folder.</summary>
    public AgentCardName NameBeside(string contract) => new(contract, SharedWith.Count > 0);
}
