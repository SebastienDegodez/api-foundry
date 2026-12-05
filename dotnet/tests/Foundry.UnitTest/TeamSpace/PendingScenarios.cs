using Reqnroll;

namespace Foundry.UnitTest.TeamSpace;

/// <summary>
/// The scenarios of the story not delivered yet, listed by their exact name: they are reported as skipped, with this
/// reason, and nothing else is. Every other scenario runs, and a step without binding or left pending fails it
/// (<c>reqnroll.json</c>: <c>missingOrPendingStepsOutcome = Error</c>). A scenario leaves the list the day its story
/// delivers it; <see cref="PendingScenariosTest"/> refuses a name no scenario carries.
/// </summary>
[Binding]
internal static class PendingScenarios
{
    public static IReadOnlyList<string> Names { get; } =
    [
        "S2_Karim obtient des fichiers identiques en générant deux fois avec la graine 4211",
        "S3_Karim est refusé quand il génère sans graine dans la configuration",

        // contract-compatibility.feature: the Java steps run AuditContracts in the Background, then the preview of the
        // correction (PreviewContractCorrectionHandler -> CorrectContract -> ClassifyCompatibility), and S8 opens the pull
        // request (OpenContractCorrectionPullRequestHandler). The audit is ported (EP-010-S02), the correction, the preview
        // and the pull request are not (EP-010-S04, EP-013): until they are, the nine scenarios wait, and the verdicts of
        // diff.classifier v1 on the real reader are checked by ContractCompatibilityReferenceTests.
        "S1_Retirer une valeur d'enum est cassant et appelle une version majeure",
        "S2_Rendre un champ de requête facultatif est compatible",
        "S3_Ajouter une valeur d'enum dans une réponse est risqué pour les clients",
        "S4_Une propriété requise ajoutée à la requête est un seul changement, cassant",
        "S5_Une opération retirée est un seul changement, sans le détail de ses champs",
        "S6_Une forme inchangée appelle une version de correctif",
        "S7_Une version non numérotée n'a pas de suggestion",
        "S9_Un contrat trop grand pour être comparé est signalé non classé, sans bloquer la prévisualisation",
        "S8_La pull request reprend la compatibilité que la prévisualisation montre",
    ];

    [BeforeScenario(Order = int.MinValue)]
    public static void SkipTheScenariosNotDeliveredYet(ScenarioContext scenario)
    {
        if (Names.Contains(scenario.ScenarioInfo.Title))
        {
            Assert.Skip("Pending scenario (not delivered yet): " + scenario.ScenarioInfo.Title);
        }
    }
}
