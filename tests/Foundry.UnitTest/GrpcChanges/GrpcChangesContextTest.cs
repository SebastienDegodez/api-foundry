using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;

namespace Foundry.UnitTest.GrpcChanges;

/// <summary>
/// The Markdown of the « Changements » page of a gRPC service, the text the agent reads too: what Foundry compares, each method and each
/// message with what uses it, each change worded by its field, what it does to the exchanges and to the code, and the name of the next service.
/// </summary>
public sealed class GrpcChangesContextTest
{
    private static readonly SchemaElementViewModel Request = new("message", "RefundRequest", ["CreateRefund", "Preview"], 0);

    [Fact]
    public void A_message_is_written_with_the_methods_that_use_it_its_changes_and_their_two_effects()
    {
        var written = Written(Page(Request, Change("sent", "amount", "renumbered", "added", "breaking", "2 → 5") with { Effects = new("broken", "kept") }));

        Assert.Contains(string.Join('\n', [
            "### message",
            "",
            "Texte du contrat :",
            "",
            "```text",
            "RefundRequest",
            "utilisé par CreateRefund, Preview",
            "```",
            "",
            "Texte du contrat :",
            "",
            "```text",
            "Changement : champ amount : le numéro change (2 → 5)",
            "```",
            "",
            "Classement : cassant",
            "",
            "Pour un client : les échanges cassent · le code du client ne change pas",
        ]), written, StringComparison.Ordinal);
        Assert.DoesNotContain("Consommateurs vus", written, StringComparison.Ordinal);
        Assert.DoesNotContain("est un autre service", written, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("method", "méthode")]
    [InlineData("message", "message")]
    [InlineData("enum", "énumération")]
    public void An_element_is_written_by_its_kind_and_its_name(string kind, string title) => Assert.Contains(
        $"### {title}\n\nTexte du contrat :\n\n```text\nThing\n```\n",
        Written(Page(new SchemaElementViewModel(kind, "Thing", [], 0), Change("", "", "obsolete", "added", "compatible"))), StringComparison.Ordinal);

    [Fact]
    public void A_REST_change_tells_no_effect() => Assert.DoesNotContain("Pour un client", Written(Page(Request, Change("sent", "amount", "renumbered", "added", "breaking", "2 → 5"))), StringComparison.Ordinal);

    [Theory]
    [InlineData("fr", "commentaires|json_name|règles de validation|adresses HTTP|valeurs par défaut|extensions|noms réservés|qu'aucune méthode n'utilise|métadonnées|délais|équipes abonnées")]
    [InlineData("en", "comments|json_name|validation rules|HTTP addresses|default values|extensions|reserved names|no method uses|metadata|deadlines|subscribed teams")]
    public void All_that_Foundry_does_not_compare_is_said(string language, string parts) =>
        Assert.All(parts.Split('|'), part => Assert.Contains(part, Written(Page(Request), Of(language)), StringComparison.Ordinal));

    [Theory]
    [InlineData("fr", "La v2 est un autre service, acme.payments.v2.RefundService : un client n'y passe qu'en changeant son code.")]
    [InlineData("en", "v2 is another service, acme.payments.v2.RefundService: a client only moves to it by changing its code.")]
    public void The_next_version_is_named_as_the_other_service_it_is(string language, string sentence)
    {
        var written = Written(new ApiChangesViewModel([Comparison([]) with { ProposedVersion = "v2", ProposedApi = "acme.payments.v2.RefundService" }]) { Grpc = true }, Of(language));

        Assert.Contains($"\n{sentence}\n", written, StringComparison.Ordinal);
        Assert.Contains("\n## v1 → v2\n", written, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("fr", "La même pull request touche aussi acme.payments.v2.RefundService : Foundry ne montre pas cette autre comparaison.")]
    [InlineData("en", "The same pull request also touches acme.payments.v2.RefundService: Foundry does not show that other comparison.")]
    public void The_other_version_the_pull_request_touches_is_said_not_shown(string language, string sentence)
    {
        Assert.Contains($"\n{sentence}\n", Written(new ApiChangesViewModel([Comparison([]) with { LeftAside = "acme.payments.v2.RefundService" }]) { Grpc = true }, Of(language)), StringComparison.Ordinal);
        Assert.DoesNotContain("pull request touche aussi", Written(new ApiChangesViewModel([Comparison([])]) { Grpc = true }), StringComparison.Ordinal);
    }

    [Fact]
    public void A_service_that_changes_nothing_says_so_of_what_Foundry_compares_only_with_the_types_no_file_declares()
    {
        var written = Written(new ApiChangesViewModel([Comparison([]) with { NotCompared = new UncomparedPlacesViewModel([new UncomparedPlaceOfChangesViewModel(null, ["acme.Card"], "undeclared", string.Empty)], 0) }]) { Grpc = true });

        Assert.Contains("\nAucun changement dans ce que Foundry compare.\n", written, StringComparison.Ordinal);
        Assert.Contains("\nacme.Card : le contrat ne dit pas ce qu'est ce type\n", written, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("", "", "operation", "removed", "", "opération retirée")]
    [InlineData("", "", "obsolete", "added", "", "abandon annoncé (deprecated)")]
    [InlineData("", "", "obsolete", "removed", "", "abandon qui n'est plus annoncé")]
    [InlineData("sent", "note", "obsolete", "added", "", "champ note : abandon annoncé (deprecated)")]
    [InlineData("sent", "= LOST", "obsolete", "added", "", "valeur LOST : abandon annoncé (deprecated)")]
    [InlineData("sent", "= LOST", "obsolete", "removed", "", "valeur LOST : abandon qui n'est plus annoncé")]
    [InlineData("sent", "note", "obsolete", "removed", "", "champ note : abandon qui n'est plus annoncé")]
    [InlineData("sent", "", "stream", "added", "", "la requête devient un flux")]
    [InlineData("received", "", "stream", "added", "", "la réponse devient un flux")]
    [InlineData("sent", "", "stream", "removed", "", "la requête n'est plus un flux")]
    [InlineData("received", "", "stream", "removed", "", "la réponse n'est plus un flux")]
    [InlineData("sent", "", "exchanged", "added", "A → B", "la requête devient un autre message (A → B)")]
    [InlineData("received", "", "exchanged", "added", "A → B", "la réponse devient un autre message (A → B)")]
    [InlineData("sent", "note", "field", "added", "", "champ note ajouté")]
    [InlineData("sent", "note", "field", "removed", "", "champ note retiré")]
    [InlineData("received", "= LOST", "enum-value", "added", "LOST", "valeur LOST ajoutée")]
    [InlineData("received", "= LOST", "enum-value", "removed", "LOST", "valeur LOST retirée")]
    [InlineData("received", "= LOST", "renumbered", "added", "3 → 4", "valeur LOST : le numéro change (3 → 4)")]
    [InlineData("received", "= LOST", "renamed", "added", "GONE", "valeur LOST renommée GONE, même numéro")]
    [InlineData("sent", "reason", "renamed", "added", "cause", "champ reason renommé cause, même numéro")]
    [InlineData("sent", "", "renamed", "added", "Refund", "renommé Refund")]
    [InlineData("sent", "size", "retyped", "added", "int32 → string", "champ size : le type change (int32 → string)")]
    [InlineData("sent", "size", "retyped-alike", "added", "int32 → int64", "champ size : le type change (int32 → int64), compatible en binaire")]
    [InlineData("sent", "note", "regrouped", "added", "to", "champ note entre dans le choix to, avec d'autres champs")]
    [InlineData("sent", "note", "regrouped", "removed", "to", "champ note sort du choix to, qui garde d'autres champs")]
    [InlineData("sent", "note", "regrouped-alike", "added", "to", "champ note entre dans le choix to, à côté des mêmes champs qu'avant")]
    [InlineData("sent", "note", "regrouped-alike", "removed", "to", "champ note sort du choix to, où il était seul")]
    [InlineData("sent", "note", "presence", "added", "", "champ note : le code distingue désormais un champ absent (optional)")]
    [InlineData("sent", "note", "presence", "removed", "", "champ note : le code ne distingue plus un champ absent (optional)")]
    [InlineData("sent", "note", "required", "added", "", "champ note : il devient obligatoire (required)")]
    [InlineData("sent", "note", "required", "removed", "", "champ note : il n'est plus obligatoire (required)")]
    [InlineData("sent", "note", "unreserved", "added", "5", "numéro 5 retiré sans être réservé : il peut resservir avec un autre sens")]
    [InlineData("sent", "", "unreserved", "added", "5 to 8", "numéro 5 to 8 : il n'est plus réservé et peut resservir avec un autre sens")]
    [InlineData("both", "note", "required", "added", "", "champ note : il devient obligatoire (required)")]
    [InlineData("sent", "", "reused", "added", "note = 5", "numéro réservé réutilisé : note = 5")]
    public void Each_change_is_worded_by_its_field_its_value_or_its_side(string part, string location, string kind, string sign, string value, string sentence) =>
        Assert.Contains($"\nChangement : {sentence}\n", Written(Page(Request, Change(part, location, kind, sign, "risky", value))), StringComparison.Ordinal);

    [Fact]
    public void A_field_added_that_the_client_must_send_says_so() =>
        Assert.Contains("\nChangement : champ note ajouté, obligatoire\n", Written(Page(Request, Change("sent", "note", "field", "added", "breaking"))), StringComparison.Ordinal);

    [Theory]
    [InlineData("renumbered", "added", "breaking", "broken", "kept")]
    [InlineData("reused", "added", "breaking", "broken", "kept")]
    [InlineData("unreserved", "added", "risky", "uncertain", "kept")]
    [InlineData("renamed", "added", "risky", "binary", "changed")]
    [InlineData("regrouped-alike", "added", "risky", "binary", "changed")]
    [InlineData("presence", "removed", "risky", "binary", "changed")]
    [InlineData("field", "removed", "risky", "binary", "changed")]
    [InlineData("field", "added", "compatible", "kept", "kept")]
    [InlineData("field", "added", "breaking", "broken", "changed")]
    [InlineData("retyped-alike", "added", "risky", "uncertain", "changed")]
    [InlineData("retyped", "added", "breaking", "broken", "changed")]
    [InlineData("regrouped", "removed", "breaking", "broken", "changed")]
    [InlineData("enum-value", "added", "risky", "uncertain", "kept")]
    [InlineData("enum-value", "added", "compatible", "kept", "kept")]
    [InlineData("enum-value", "removed", "breaking", "broken", "changed")]
    [InlineData("obsolete", "added", "compatible", "kept", "kept")]
    [InlineData("obsolete", "removed", "compatible", "kept", "kept")]
    [InlineData("operation", "added", "compatible", "kept", "kept")]
    [InlineData("operation", "removed", "breaking", "broken", "changed")]
    [InlineData("stream", "added", "breaking", "broken", "changed")]
    [InlineData("exchanged", "added", "breaking", "broken", "changed")]
    [InlineData("required", "added", "breaking", "broken", "changed")]
    [InlineData("required", "removed", "breaking", "broken", "changed")]
    public void A_change_of_a_service_tells_what_it_does_to_the_exchanges_and_to_the_code(string kind, string sign, string verdict, string exchanges, string code)
    {
        var change = Change("sent", "", kind, sign, verdict);

        Assert.Equal(new ChangeEffectsViewModel(exchanges, code), ChangeEffectsViewModel.Of(new OperationKey("MESSAGE In"), change));
        Assert.Null(ChangeEffectsViewModel.Of(new OperationKey("GET /refunds"), change));
    }

    private static Language Of(string language) => language == "fr" ? Language.French : Language.English;

    private static ApiChangeViewModel Change(string part, string location, string kind, string sign, string verdict, string value = "") =>
        new(part, location.Split(' ', StringSplitOptions.RemoveEmptyEntries), kind, value, sign, verdict);

    private static ApiChangesViewModel Page(SchemaElementViewModel element, params ApiChangeViewModel[] changes) =>
        new([Comparison([.. changes.Take(1).Select(_ => new OperationChangesViewModel(element.Name, "MESSAGE " + element.Name, changes) { Grpc = element })])]) { Grpc = true };

    private static VersionComparisonViewModel Comparison(IReadOnlyList<OperationChangesViewModel> operations) =>
        new("v1", "v1", VersionComparisonViewModel.Proposed, null,
            new ProposingPullRequestViewModel("acme/payments-contracts", 7, new Uri("https://github.com/acme/payments-contracts/pull/7"), "c0ffee1"),
            new DateTimeOffset(2026, 12, 9, 8, 0, 0, TimeSpan.Zero), false, operations);

    private static string Written(ApiChangesViewModel page, Language? language = null) =>
        new WriteChangesContextUseCase(new MessagesOperationContextWording()).Handle(new WriteChangesContextQuery(new ApiName("acme.payments.v1.RefundService"), page, language ?? Language.French));
}
