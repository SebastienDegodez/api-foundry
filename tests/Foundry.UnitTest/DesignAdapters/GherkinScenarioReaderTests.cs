using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.DesignAdapters;

/// <summary>The Anti-Corruption Layer over Cucumber's Gherkin parser (story #18).</summary>
public sealed class GherkinScenarioReaderTests
{


    [Fact]
    public async Task The_async_reader_reads_the_scenarios_the_sync_reader_reads()
    {
        var feature = new FeatureDocument(FeaturePath, "Feature: Pastry\n  Scenario: Order a pastry\n    Given a pastry\n");

        var read = await reader.ReadAsync(feature, TestContext.Current.CancellationToken);

        Assert.Single(read);
        Assert.Equal(reader.Read(feature).Count, read.Count);
    }

    private const string FeaturePath = "features/pastry.feature";
    private readonly GherkinScenarioReader reader = new();

    [Fact]
    public void ReadsScenariosOutlinesAndRulesWithTheirTagsStepsAndRows()
    {
        var scenarios = reader.Read(new FeatureDocument(FeaturePath, """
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
            """));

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
    public void AScenarioOfARuleInheritsTheRuleTagsAndAnUnnamedScenarioIsRead()
    {
        var scenarios = reader.Read(new FeatureDocument(FeaturePath, """
            Feature: Pâtisseries

              Scenario:
                When Claire attend

              @operation:GET_/pastry/{name}
              Rule: Consultation
                Scenario: Consulter un éclair
                  When Claire consulte l'éclair
            """));

        Assert.Equal([null, new OperationKey("GET /pastry/{name}")], scenarios.Select(scenario => scenario.TaggedOperation()));
        Assert.Equal(
            ["features/pastry.feature#scenario", "features/pastry.feature#consulter-un-eclair"],
            scenarios.Select(scenario => scenario.Reference().Text()));
    }

    [Fact]
    public void AScenarioOfAnUntaggedRuleInheritsTheFeatureTags()
    {
        var scenarios = reader.Read(new FeatureDocument(FeaturePath, """
            @operation:GET_/pastry
            Feature: Pâtisseries

              Rule: Consultation
                Scenario: Lister les pâtisseries
                  When Claire liste les pâtisseries
            """));

        Assert.Equal([new OperationKey("GET /pastry")], scenarios.Select(scenario => scenario.TaggedOperation()));
    }

    [Fact]
    public void AScenarioRunsTheFeatureBackgroundThenTheRuleBackgroundBeforeItsOwnStepsKeptApart()
    {
        var scenarios = reader.Read(new FeatureDocument(FeaturePath, """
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
            """));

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
    public void AFeatureIsRequired() => Assert.Throws<ArgumentNullException>("feature", () => reader.Read(null!));

    [Fact]
    public void ADocumentGherkinCannotParseHoldsNoScenario() =>
        Assert.Empty(reader.Read(new FeatureDocument(FeaturePath, "pas du Gherkin\n  Scenario sans deux-points")));

    [Fact]
    public void AFrenchFeatureIsReadInItsLanguageAndAColumnNamedTwiceKeepsItsLastCell()
    {
        var scenarios = reader.Read(new FeatureDocument(FeaturePath, """
            # language: fr
            Fonctionnalité: Pâtisseries

              Plan du scénario: Commander
                Quand Claire commande un <nom>

                Exemples:
                  | nom    | nom   | taille |
                  | Eclair | Flan  | M      |
            """));

        var row = Assert.Single(Assert.Single(scenarios).Rows().Rows);
        Assert.Equal([KeyValuePair.Create("nom", "Flan"), KeyValuePair.Create("taille", "M")], row);
    }
}
