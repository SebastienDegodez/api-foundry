using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.DesignAdapters;

/// <summary>The Anti-Corruption Layer over Cucumber's Gherkin parser (story #18).</summary>
public sealed class GherkinScenarioReaderTests
{
    private const string FeaturePath = "features/pastry.feature";
    private readonly GherkinScenarioReader reader = new();

    [Fact]
    public async Task ReadsScenariosOutlinesAndRulesWithTheirTagsStepsAndRows()
    {
        var scenarios = await reader.ReadAsync(new FeatureDocument(FeaturePath, """
            @pastry
            Feature: Pâtisseries

              @operation:GET_/pastry/{name}
              Scenario: Consulter un millefeuille
                When Claire consulte le millefeuille

              Scenario Outline: Commander une pâtisserie
                When Claire commande un <name> taille <size>

                Examples:
                  | name   | size |
                  | Eclair | M    |

              Rule: Livraison
                Scenario: Suivre une livraison
                  When Claire suit sa livraison
            """), TestContext.Current.CancellationToken);

        Assert.Equal(
            [
                new Scenario(
                    Scenario.Of(FeaturePath, "Consulter un millefeuille", [], [], ScenarioRows.None()).Reference(),
                    "Consulter un millefeuille", new OperationKey("GET /pastry/{name}"),
                    ["Claire consulte le millefeuille"], ScenarioRows.None()),
                Scenario.Of(FeaturePath, "Commander une pâtisserie", [], ["Claire commande un <name> taille <size>"],
                    new ScenarioRows([new OrderedDictionary<string, string> { ["name"] = "Eclair", ["size"] = "M" }])),
                Scenario.Of(FeaturePath, "Suivre une livraison", [], ["Claire suit sa livraison"], ScenarioRows.None()),
            ],
            scenarios);
    }

    [Fact]
    public async Task AScenarioOfARuleInheritsTheRuleTagsAndAnUnnamedScenarioIsRead()
    {
        var scenarios = await reader.ReadAsync(new FeatureDocument(FeaturePath, """
            Feature: Pâtisseries

              Scenario:
                When Claire attend

              @operation:GET_/pastry/{name}
              Rule: Consultation
                Scenario: Consulter un éclair
                  When Claire consulte l'éclair
            """), TestContext.Current.CancellationToken);

        Assert.Equal([null, new OperationKey("GET /pastry/{name}")], scenarios.Select(scenario => scenario.TaggedOperation()));
        Assert.Equal(
            ["features/pastry.feature#scenario", "features/pastry.feature#consulter-un-eclair"],
            scenarios.Select(scenario => scenario.Reference().Text()));
    }

    [Fact]
    public async Task AScenarioOfAnUntaggedRuleInheritsTheFeatureTags()
    {
        var scenarios = await reader.ReadAsync(new FeatureDocument(FeaturePath, """
            @operation:GET_/pastry
            Feature: Pâtisseries

              Rule: Consultation
                Scenario: Lister les pâtisseries
                  When Claire liste les pâtisseries
            """), TestContext.Current.CancellationToken);

        Assert.Equal([new OperationKey("GET /pastry")], scenarios.Select(scenario => scenario.TaggedOperation()));
    }

    [Fact]
    public async Task AScenarioRunsTheFeatureBackgroundThenTheRuleBackgroundBeforeItsOwnStepsKeptApart()
    {
        var scenarios = await reader.ReadAsync(new FeatureDocument(FeaturePath, """
            Feature: Pâtisseries

              Background:
                Given Claire ouvre la boutique
                And Claire se connecte

              Scenario: Consulter un millefeuille
                When Claire consulte le millefeuille

              Rule: Livraison
                Background:
                  Given Claire choisit la livraison

                Scenario: Suivre une livraison
                  When Claire suit sa livraison

              Rule: Retrait
                Scenario: Retirer une commande
                  When Claire retire sa commande
            """), TestContext.Current.CancellationToken);

        Assert.Equal(
            [
                ["Claire ouvre la boutique", "Claire se connecte", "Claire consulte le millefeuille"],
                ["Claire ouvre la boutique", "Claire se connecte", "Claire choisit la livraison", "Claire suit sa livraison"],
                ["Claire ouvre la boutique", "Claire se connecte", "Claire retire sa commande"],
            ],
            scenarios.Select(scenario => scenario.Run()));
        Assert.Equal(
            [["Claire consulte le millefeuille"], ["Claire suit sa livraison"], ["Claire retire sa commande"]],
            scenarios.Select(scenario => scenario.Steps()));
    }

    [Fact]
    public async Task AFeatureIsRequired() =>
        await Assert.ThrowsAsync<ArgumentNullException>("feature", async () => await reader.ReadAsync(null!, TestContext.Current.CancellationToken));

    [Fact]
    public async Task ADocumentGherkinCannotParseHoldsNoScenario() =>
        Assert.Empty(await reader.ReadAsync(new FeatureDocument(FeaturePath, "pas du Gherkin\n  Scenario sans deux-points"), TestContext.Current.CancellationToken));

    [Fact]
    public async Task AFrenchFeatureIsReadInItsLanguageAndAColumnNamedTwiceKeepsItsLastCell()
    {
        var scenarios = await reader.ReadAsync(new FeatureDocument(FeaturePath, """
            # language: fr
            Fonctionnalité: Pâtisseries

              Plan du scénario: Commander
                Quand Claire commande un <nom>

                Exemples:
                  | nom    | nom   | taille |
                  | Eclair | Flan  | M      |
            """), TestContext.Current.CancellationToken);

        var row = Assert.Single(Assert.Single(scenarios).Rows().Rows);
        Assert.Equal([KeyValuePair.Create("nom", "Flan"), KeyValuePair.Create("taille", "M")], row);
    }
}
