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

        // api-ownership.feature: the scenarios that generate examples, send a contract file or ask for a correction
        // wait for EP-011 (design/GenerateExamples) / proposal stack. S10 lists the APIs, then generates.
        "S2_payments-team ne propose pas d'exemples pour l'API de shipping-team",
        "S3_Une API commune se modifie par toutes les équipes",
        "S5_Une API passée à une autre équipe depuis son audit ne se corrige plus",
        "S7_Un fichier envoyé ou des scénarios d'une API d'une autre équipe ne donnent pas d'exemples",
        "S8_Le fichier d'une API que Microcks ne connaît pas reste celui de l'équipe",
        "S10_Une API importée d'un dépôt Azure DevOps appartient à l'équipe liée à son organisation",

        // api-owner-unknown.feature: S1 generates examples and sends a file (waits for EP-011 / proposal stack).
        "S1_L'API d'un importeur dont le dernier import a échoué a un propriétaire inconnu et ne se modifie pas",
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
