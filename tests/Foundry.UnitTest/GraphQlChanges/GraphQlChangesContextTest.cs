using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;

namespace Foundry.UnitTest.GraphQlChanges;

/// <summary>
/// The Markdown of the « Changements » page of a GraphQL API, the text the agent reads too: what Foundry compares, each operation and each
/// type with what leads to it, each change worded by its field or its argument, and what was not compared, never told as unchanged.
/// </summary>
public sealed class GraphQlChangesContextTest
{
    private static readonly DateTimeOffset Compared = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);
    private static readonly GraphQlElementViewModel Film = new("type", "Film", ["QUERY film", "QUERY search"], 0);

    [Fact]
    public void A_type_is_written_with_the_operations_that_use_it_and_its_changes()
    {
        var written = Written(Page(Film, Change("output", "rating", "property", "removed", "breaking")));

        Assert.Contains(string.Join('\n', [
            "### type",
            "",
            "Texte du contrat :",
            "",
            "```text",
            "Film",
            "utilisé par QUERY film, QUERY search",
            "```",
            "",
            "Texte du contrat :",
            "",
            "```text",
            "Changement : champ rating retiré",
            "```",
            "",
            "Classement : cassant",
        ]), written, StringComparison.Ordinal);
        Assert.Contains("\nFoundry compare les requêtes, les modifications et les abonnements, puis les types", written, StringComparison.Ordinal);
        Assert.DoesNotContain("Foundry compare les canaux", written, StringComparison.Ordinal);
        Assert.DoesNotContain("Consommateurs vus", written, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("query", "requête")]
    [InlineData("mutation", "modification")]
    [InlineData("subscription", "abonnement")]
    public void An_operation_is_written_by_its_kind_and_its_name_alone(string kind, string title)
    {
        var written = Written(Page(new GraphQlElementViewModel(kind, "film", [], 0), Change("", "", "operation", "removed", "breaking")));

        Assert.Contains($"### {title}\n\nTexte du contrat :\n\n```text\nfilm\n```\n", written, StringComparison.Ordinal);
        Assert.Contains("\nChangement : opération retirée\n", written, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1, "utilisé par QUERY film, QUERY search, et 1 autre opération")]
    [InlineData(3, "utilisé par QUERY film, QUERY search, et 3 autres opérations")]
    public void The_operations_not_named_are_counted(int others, string sentence) =>
        Assert.Contains($"\n{sentence}\n", Written(Page(Film with { OtherCalls = others }, Change("output", "rating", "property", "removed", "breaking"))), StringComparison.Ordinal);

    [Theory]
    [InlineData("fr", "descriptions|raisons d'un abandon|autres directives|règles d'un scalaire|types qu'aucune opération n'utilise|limites du serveur|équipes abonnées")]
    [InlineData("en", "descriptions|reasons of a deprecation|other directives|rules of a scalar|types no operation uses|limits of the server|subscribed teams")]
    public void All_that_Foundry_does_not_compare_is_said(string language, string parts)
    {
        var scope = Written(Page(Film), language == "fr" ? Language.French : Language.English);

        Assert.All((string[])[.. parts.Split('|'), "@specifiedBy", "@deprecated", "@oneOf"], part => Assert.Contains(part, scope, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("", "", "deprecated", "added", "compatible", "", "opération : abandon annoncé (@deprecated)")]
    [InlineData("output", "rating", "deprecated", "added", "compatible", "", "champ rating : abandon annoncé (@deprecated)")]
    [InlineData("output", "rating", "deprecated", "removed", "compatible", "", "champ rating : abandon qui n'est plus annoncé")]
    [InlineData("output", "HORROR", "deprecated", "added", "compatible", "HORROR", "valeur HORROR : abandon annoncé (@deprecated)")]
    [InlineData("output", "", "type", "removed", "breaking", "[Film]", "résultat n'est plus de type [Film]")]
    [InlineData("output", "", "type", "added", "risky", "[Film]", "résultat devient de type [Film]")]
    [InlineData("output", "[]", "non-null", "removed", "breaking", "", "élément du résultat peut désormais être vide")]
    [InlineData("output", "similar []", "non-null", "added", "compatible", "", "champ similar[] ne peut plus être vide")]
    [InlineData("input", "() locale", "parameter", "added", "breaking", "", "argument locale ajouté, obligatoire")]
    [InlineData("input", "() locale", "parameter", "added", "compatible", "", "argument locale ajouté")]
    [InlineData("input", "() locale", "parameter", "removed", "breaking", "", "argument locale retiré")]
    [InlineData("output", "similar () first", "required", "added", "breaking", "", "argument first de similar devient obligatoire")]
    [InlineData("output", "similar () ids []", "non-null", "added", "breaking", "", "argument ids[] de similar n'accepte plus une valeur vide")]
    [InlineData("input", "stars", "non-null", "removed", "compatible", "", "champ stars accepte désormais une valeur vide")]
    [InlineData("input", "stars", "property", "added", "breaking", "", "champ stars ajouté, obligatoire")]
    [InlineData("input", "stars", "property", "added", "compatible", "", "champ stars ajouté")]
    [InlineData("input", "stars", "required", "removed", "compatible", "", "champ stars n'est plus obligatoire")]
    [InlineData("input", "stars", "default", "added", "compatible", "5", "champ stars : valeur par défaut 5 ajoutée")]
    [InlineData("input", "stars", "default", "removed", "risky", "5", "champ stars : valeur par défaut 5 retirée")]
    [InlineData("output", "DRAMA", "enum-value", "added", "risky", "DRAMA", "valeur DRAMA ajoutée à celles que le client reçoit")]
    [InlineData("input", "DRAMA", "enum-value", "added", "compatible", "DRAMA", "valeur DRAMA ajoutée à celles que le client envoie")]
    [InlineData("output", "[oneOf] Shop", "member", "added", "risky", "Shop", "Shop ajouté aux types possibles")]
    [InlineData("output", "", "implements", "removed", "breaking", "Node", "n'implémente plus Node")]
    [InlineData("output", "", "implements", "added", "compatible", "Node", "implémente désormais Node")]
    [InlineData("output", "", "nature", "removed", "breaking", "object", "n'est plus un objet")]
    [InlineData("output", "", "nature", "added", "risky", "interface", "devient une interface")]
    [InlineData("output", "", "nature", "added", "risky", "union", "devient une union")]
    [InlineData("output", "", "nature", "added", "risky", "enum", "devient une énumération")]
    [InlineData("output", "", "nature", "added", "risky", "scalar", "devient un scalaire")]
    [InlineData("input", "", "nature", "added", "compatible", "input", "devient un type d'entrée")]
    [InlineData("input", "", "only-one", "added", "breaking", "", "demande désormais exactement un champ (@oneOf)")]
    [InlineData("input", "", "only-one", "removed", "compatible", "", "ne demande plus exactement un champ (@oneOf)")]
    public void Each_change_is_worded_by_its_field_or_its_argument(string part, string location, string kind, string sign, string verdict, string value, string sentence) =>
        Assert.Contains($"\nChangement : {sentence}\n", Written(Page(Film, Change(part, location, kind, sign, verdict, value))), StringComparison.Ordinal);

    [Fact]
    public void A_place_a_type_may_be_is_the_result() =>
        Assert.Contains("\nChangement : résultat n'est plus de type Shop\n", Written(Page(Film, Change("output", "[oneOf] Shop", "type", "removed", "breaking", "Shop"))), StringComparison.Ordinal);

    [Fact]
    public void A_schema_that_changes_nothing_says_so_of_what_Foundry_compares_only_with_the_types_it_does_not_declare()
    {
        var written = Written(new ApiChangesViewModel([Comparison([]) with { NotCompared = new UncomparedPlacesViewModel([new UncomparedPlaceOfChangesViewModel(null, ["Place"], "undeclared", string.Empty)], 0) }]) { GraphQl = true });

        Assert.Contains("\n## v1.0.0, même version\n", written, StringComparison.Ordinal);
        Assert.Contains("\nAucun changement dans ce que Foundry compare.\n", written, StringComparison.Ordinal);
        Assert.DoesNotContain("hors la version", written, StringComparison.Ordinal);
        Assert.Contains("\nPlace : le contrat ne dit pas ce qu'est ce type\n", written, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("1.0.0", false, "fr", "v1.0.0, même version", "Rien ne change pour les consommateurs.")]
    [InlineData("1.0.0", false, "en", "v1.0.0, same version", "Nothing changes for the consumers.")]
    [InlineData("1.0.0", true, "en", "v1.0.0, same version", "No change in what Foundry compares.")]
    [InlineData("2.0.0", true, "fr", "v1.0.0 → v2.0.0", "Aucun changement dans ce que Foundry compare, hors la version.")]
    [InlineData("2.0.0", false, "fr", "v1.0.0 → v2.0.0", "Rien ne change pour les consommateurs, hors la version.")]
    public void A_comparison_names_its_version_once_when_it_keeps_it(string proposed, bool graphQl, string language, string title, string note)
    {
        var written = Written(new ApiChangesViewModel([Comparison([]) with { ProposedVersion = proposed }]) { GraphQl = graphQl }, language == "fr" ? Language.French : Language.English);

        Assert.Contains($"\n## {title}\n", written, StringComparison.Ordinal);
        Assert.Contains($"\n{note}\n", written, StringComparison.Ordinal);
    }

    private static ApiChangeViewModel Change(string part, string location, string kind, string sign, string verdict, string value = "") =>
        new(part, location.Split(' ', StringSplitOptions.RemoveEmptyEntries), kind, value, sign, verdict);

    private static ApiChangesViewModel Page(GraphQlElementViewModel element, params ApiChangeViewModel[] changes) =>
        new([Comparison([.. changes.Take(1).Select(_ => new OperationChangesViewModel(element.Name, "TYPE Film", changes) { GraphQl = element })])]) { GraphQl = true };

    private static VersionComparisonViewModel Comparison(IReadOnlyList<OperationChangesViewModel> operations) =>
        new("1.0.0", "1.0.0", VersionComparisonViewModel.Proposed, null,
            new ProposingPullRequestViewModel("acme/films-contracts", 7, new Uri("https://github.com/acme/films-contracts/pull/7"), "c0ffee1"),
            Compared, false, operations);

    private static string Written(ApiChangesViewModel page, Language? language = null) =>
        new WriteChangesContextUseCase(new MessagesOperationContextWording()).Handle(new WriteChangesContextQuery(new ApiName("films-graph"), page, language ?? Language.French));
}
