using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.IntegrationTest.Mcp;

/// <summary>The cards of the agents payments-team declared for acme-payments, that Karim sees, and for acme-ledger, private to it.</summary>
internal static class PaymentsAgents
{
    /// <summary>The file as the team wrote it, its blanks and its accents included.</summary>
    public const string Card = "{\r\n  \"name\": \"Agent paiements\", \"description\": \"Rembourse.\", \"version\": \"1.0.0\", \"capabilities\": {},\n\t\"defaultInputModes\": [\"text/plain\"], \"defaultOutputModes\": [\"text/plain\"],\n\t\"supportedInterfaces\": [{ \"url\": \"https://agents.acme.example/paiements\", \"protocolBinding\": \"JSONRPC\", \"protocolVersion\": \"1.0\" }],\n\t\"skills\": [{ \"id\": \"echelonner\", \"name\": \"Échelonner une dette\", \"description\": \"Propose un plan.\", \"tags\": [\"créance\"] }]\n}\n";

    public static async Task KeepAsync(IAgentCardsStoreGateway store)
    {
        var card = new FolderAgentCard(new KeptAgentCard(new PublishedAgentCard(new RepositoryFile("agent-card.json", new RepositoryContent(new BlobId("aa11"), null)), new RepositoryText(Card, null)), null), []);
        await store.WriteAsync(new ApiName(PaymentsGuides.Api), card, CancellationToken.None);
        await store.WriteAsync(new ApiName("acme-ledger"), card, CancellationToken.None);
    }
}
