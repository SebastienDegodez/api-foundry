namespace Foundry.Domain.Catalogue;

/// <summary>
/// How the card of the agent of an API is named beside its contract: <c>agent-card.json</c>, as the A2A format names it, or, in a folder that
/// several APIs share, by the name of the file of its contract, <c>orders.agent-card.json</c> beside <c>orders.yaml</c>.
/// </summary>
public sealed record AgentCardName(string Contract, bool FolderShared)
{
    private const string Standard = "agent-card.json";

    /// <summary>The card of the API among the files of the folder, the one named by its contract first; none when the folder holds none.</summary>
    public RepositoryFile? In(IReadOnlyList<RepositoryFile> folder) =>
        folder.FirstOrDefault(file => file.Name == ByContract()) ?? folder.FirstOrDefault(file => !FolderShared && file.Name == Standard);

    /// <summary>Whether this file is left aside: nothing says which API of the folder it is the card of.</summary>
    public bool LeavesAside(RepositoryFile? file) => FolderShared && file?.Name == Standard;

    private string ByContract() => (Contract.LastIndexOf('.') is > 0 and var end ? Contract[..end] : Contract) + "." + Standard;
}
