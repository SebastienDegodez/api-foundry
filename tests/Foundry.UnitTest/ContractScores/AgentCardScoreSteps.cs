// Bindings of agent-card-score.feature, on the state of ContractScoreSteps: the card is kept in the real store of the catalogue, read by
// the real reader, as the pass keeps it before the scorings are planned. Nothing else than the card changes between two passes.
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.AgentCards;
using Reqnroll;

namespace Foundry.UnitTest.ContractScores;

public sealed partial class ContractScoreSteps
{
    private int cardsWritten;

    [Given("^(.+ API) a une carte d'agent (valide|invalide)$")]
    [Given("^la carte d'agent de (.+ API) est maintenant (valide|invalide)$")]
    public async Task ACard(string api, string form)
    {
        var text = new RepositoryText(form == "valide" ? WrittenCard.With("version", $"\"{cardsWritten}\"") : WrittenCard.With("skills", "[]"), DateTimeOffset.UnixEpoch);
        var file = new RepositoryFile("agent-card.json", new RepositoryContent(new BlobId($"aa{cardsWritten++}"), null));
        var kept = await Cards().OfAsync(new ApiName(api), Stop);
        await Cards().WriteAsync(new ApiName(api), new FolderAgentCard(kept.Following(file, text, new AgentCardReader().Read(text.Written)), []), Stop);
    }

    [Given("^la carte d'agent de l'API d'événements est invalide$")]
    public Task ACardOfEvents() => ACard("Quotes Events", "invalide");

    [Given("^la carte d'agent de (.+ API) est retirée$")]
    public Task CardWithdrawn(string api) => Cards().WriteAsync(new ApiName(api), FolderAgentCard.None, Stop);

    private AgentCardsStore Cards() => new(new ApiDocumentFiles(shared.FullName, AgentCardsStore.Folder));
}
