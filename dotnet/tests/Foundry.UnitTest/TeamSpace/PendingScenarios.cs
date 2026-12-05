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

        // traffic-reception.feature: these four open the traffic candidates of an API through Test design
        // (ListTrafficCandidates, ProposeTrafficExamples, ListTeamContracts, the contract reader) and Proposal and
        // decision (SubmitProposal, RetrieveProposal), with Team context's owner of a repository and the generation
        // settings. The reception itself (EP-012-S01) is ported and its other scenarios run; these wait for the
        // stories that port Test design's traffic candidates and the proposal.
        "S4_Les échanges reçus deviennent des candidats rattachés à leur opération sans trafic brut dans le fichier proposé",
        "S5_Une API d'une autre équipe a ses candidats montrés avec son équipe, jamais proposés ; une API commune se propose",
        "S8_Une API du dépôt lié à l'équipe est la sienne : ses candidats viennent de son dépôt, sans avertissement",
        "S9_Ouvrir les candidats d'une API que le trafic n'a pas atteinte est refusé",

        // har-import.feature: the Java steps wire ImportHarFile's port ApiHosts to Test design's ListServedHostsHandler
        // (ListTeamContracts and the ContractServers port) in the composition of every scenario, and its Background
        // serves API Pastry through it; ListServedHosts is not ported yet (Test design), and a stub of ApiHosts would
        // bypass what the scenarios prove. S6 and S11 also open the traffic candidates and the proposal. All thirteen
        // wait; the HAR reader itself (EP-012-S02) is proven by HarImport/HarRecordingsTests on the Java reference files.
        "S1_Les 18 requêtes vers l'hôte d'API Pastry deviennent 18 échanges de payments-team, au même modèle que l'OTLP",
        "S2_Les 6 requêtes vers un autre hôte sont ignorées et comptées dans le rapport d'import",
        "S3_Un HAR portant 2 en-têtes Authorization non masqués est refusé et le message nomme l'en-tête à masquer",
        "S4_Un en-tête d'authentification masqué est accepté, puis retiré de l'échange gardé",
        "S5_Un cookie de session non masqué dans une réponse refuse aussi l'import",
        "S6_Les échanges importés deviennent des candidats d'API Pastry 2.0, comme ceux de l'OTLP",
        "S7_Un HAR dont aucune requête ne vise un hôte des contrats n'ajoute rien",
        "S8_Une clé d'API non masquée dans l'URL refuse l'import et le message nomme le paramètre à masquer",
        "S9_Une clé d'API masquée dans l'URL est acceptée, puis retirée de l'échange gardé",
        "S12_Un paramètre d'URL au nom courant, comme code ou token, n'est pas pris pour une clé et l'import passe",
        "S13_La clé d'API qu'un contrat déclare dans l'URL refuse l'import quand elle n'est pas masquée",
        "S10_Quand Microcks ne répond plus, l'import est refusé plutôt que de tout ignorer, et rien n'est gardé",
        "S11_Le HAR d'une API d'une autre équipe donne des candidats, mais leur proposition est refusée",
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
