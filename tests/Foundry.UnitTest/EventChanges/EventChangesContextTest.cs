using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;

namespace Foundry.UnitTest.EventChanges;

/// <summary>
/// The Markdown of the « Changements » page of an Events API, the text the agent reads too: what Foundry compares, each side of a channel
/// with its direction, each change worded by its message, and what was not compared, never told as unchanged.
/// </summary>
public sealed class EventChangesContextTest
{
    private static readonly DateTimeOffset Compared = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_channel_is_written_with_its_operation_its_direction_and_its_changes()
    {
        var written = Written(Page(Change("OrderCreated payload amount", "property", "removed", "breaking")));

        Assert.Contains(string.Join('\n', [
            "### Canal",
            "",
            "Texte du contrat :",
            "",
            "```text",
            "orders/created",
            "SUBSCRIBE orders/created",
            "```",
            "",
            "l'API envoie",
            "",
            "Texte du contrat :",
            "",
            "```text",
            "Changement : OrderCreated · champ amount retiré",
            "```",
            "",
            "Classement : cassant",
        ]), written, StringComparison.Ordinal);
        Assert.Contains("\nFoundry compare les canaux, leur sens, les messages, leurs champs et leurs en-têtes. ", written, StringComparison.Ordinal);
        Assert.DoesNotContain("Consommateurs vus", written, StringComparison.Ordinal);
    }

    [Fact]
    public void A_channel_no_operation_uses_is_written_by_its_address_alone()
    {
        var page = new ApiChangesViewModel([Comparison([new OperationChangesViewModel("CHANNEL orders/legacy", "CHANNEL orders/legacy", [Change("", "channel", "removed", "breaking")])
        {
            Channel = new ChannelSideViewModel("orders/legacy", "unsaid"),
        }])])
        { Events = true };

        Assert.Contains("```text\norders/legacy\n```\n\nsens non dit par le contrat\n", Written(page), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("fr", "serveurs|paramètres d'adresse|sécurité|réglages de protocole|réponses attendues|types de contenu|identifiant de corrélation|longueur|motif|bornes|nombre d'éléments|tuples")]
    [InlineData("en", "servers|address parameters|security|protocol settings|expected replies|content types|correlation identifier|length|pattern|bounds|number of items|tuples")]
    public void All_that_Foundry_does_not_compare_is_said(string language, string parts)
    {
        var scope = Written(Page(), language == "fr" ? Language.French : Language.English);

        Assert.All((string[])[.. parts.Split('|'), "(const)", "format", "additionalProperties", "patternProperties", "if/then/else", "not"], part => Assert.Contains(part, scope, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("", "channel", "removed", "breaking", "", "canal retiré")]
    [InlineData("", "channel", "added", "compatible", "", "canal ajouté")]
    [InlineData("OrderPaid", "message", "added", "risky", "", "message OrderPaid ajouté")]
    [InlineData("OrderCreated payload", "body", "removed", "breaking", "", "OrderCreated · contenu retiré")]
    [InlineData("OrderCreated payload lines [] sku", "property", "added", "breaking", "", "OrderCreated · champ lines[].sku ajouté, obligatoire")]
    [InlineData("OrderCreated payload lines [] sku", "property", "added", "compatible", "", "OrderCreated · champ lines[].sku ajouté")]
    [InlineData("OrderCreated header traceId", "required", "added", "breaking", "", "OrderCreated · en-tête traceId devient obligatoire")]
    [InlineData("OrderCreated payload [oneOf] Card number", "type", "added", "breaking", "integer", "OrderCreated · champ Card.number devient de type integer")]
    [InlineData("OrderCreated payload [anyOf] Card", "alternative", "added", "breaking", "Card", "OrderCreated · champ Card : alternative Card ajoutée")]
    public void Each_change_is_worded_by_its_message_and_its_field(string location, string kind, string sign, string verdict, string value, string sentence)
    {
        var written = Written(Page(Change(location, kind, sign, verdict, value)));

        Assert.Contains($"\nChangement : {sentence}\n", written, StringComparison.Ordinal);
    }

    [Fact]
    public void A_version_that_changes_nothing_says_so_of_what_Foundry_compares_only()
    {
        var written = Written(Page());

        Assert.Contains("\nAucun changement dans ce que Foundry compare, hors la version.\n", written, StringComparison.Ordinal);
        Assert.DoesNotContain("Rien ne change", written, StringComparison.Ordinal);
        Assert.DoesNotContain("n'a pas comparé", written, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(1, "et 1 autre partie")]
    [InlineData(3, "et 3 autres parties")]
    public void What_was_not_compared_is_named_with_why_and_the_others_counted(int others, string? counted)
    {
        var sent = new ChannelSideViewModel("orders/created", "sends");
        var written = Written(Uncompared(new UncomparedPlacesViewModel([
            new UncomparedPlaceOfChangesViewModel(sent, ["OrderCreated", "payload"], "format", "Avro"),
            new UncomparedPlaceOfChangesViewModel(sent, ["OrderCreated", "payload", "customer"], "elsewhere", "./customer.yaml"),
            new UncomparedPlaceOfChangesViewModel(sent, ["OrderCreated", "header"], "elsewhere", string.Empty),
            new UncomparedPlaceOfChangesViewModel(sent, ["OrderPaid"], "elsewhere", "./paid.yaml"),
            new UncomparedPlaceOfChangesViewModel(new ChannelSideViewModel("orders/legacy", "unsaid"), [], "unsaid", string.Empty),
            new UncomparedPlaceOfChangesViewModel(null, ["OrderCreated"], "elsewhere", string.Empty),
        ], others)));

        IEnumerable<string> lines = [
            "```text",
            "orders/created (l'API envoie) · OrderCreated · contenu : écrit en Avro",
            "orders/created (l'API envoie) · OrderCreated · champ customer : renvoie à ./customer.yaml, que ce contrat ne contient pas",
            "orders/created (l'API envoie) · OrderCreated · en-têtes : une partie est écrite dans un autre fichier",
            "orders/created (l'API envoie) · OrderPaid : renvoie à ./paid.yaml, que ce contrat ne contient pas",
            "orders/legacy (sens non dit par le contrat) : le contrat ne dit pas si l'API envoie ou reçoit",
            "OrderCreated : une partie est écrite dans un autre fichier",
            .. counted is null ? [] : (string[])[counted],
            "```",
        ];
        Assert.Contains("\nFoundry n'a pas comparé ces parties du contrat, et ne sait pas si elles changent :\n", written, StringComparison.Ordinal);
        Assert.Contains(string.Join('\n', lines), written, StringComparison.Ordinal);
    }

    [Fact]
    public void Of_places_only_counted_the_count_is_written() =>
        Assert.Contains("\net 2 autres parties\n", Written(Uncompared(new UncomparedPlacesViewModel([], 2))), StringComparison.Ordinal);

    private static ApiChangeViewModel Change(string location, string kind, string sign, string verdict, string value = "") =>
        new(location.Length == 0 ? string.Empty : "sends", location.Split(' ', StringSplitOptions.RemoveEmptyEntries), kind, value, sign, verdict);

    private static ApiChangesViewModel Page(params ApiChangeViewModel[] changes) => new([Comparison([.. changes.Take(1).Select(_ =>
        new OperationChangesViewModel("SUBSCRIBE orders/created", "SEND orders/created", changes) { Channel = new ChannelSideViewModel("orders/created", "sends") })])])
    { Events = true };

    private static ApiChangesViewModel Uncompared(UncomparedPlacesViewModel places) => new([Comparison([]) with { NotCompared = places }]) { Events = true };

    private static VersionComparisonViewModel Comparison(IReadOnlyList<OperationChangesViewModel> operations) =>
        new("1.4.0", "2.0.0", VersionComparisonViewModel.Proposed, null,
            new ProposingPullRequestViewModel("acme/orders-contracts", 7, new Uri("https://github.com/acme/orders-contracts/pull/7"), "c0ffee1"),
            Compared, false, operations);

    private static string Written(ApiChangesViewModel page, Language? language = null) =>
        new WriteChangesContextUseCase(new MessagesOperationContextWording()).Handle(new WriteChangesContextQuery(new ApiName("orders-events"), page, language ?? Language.French));
}
