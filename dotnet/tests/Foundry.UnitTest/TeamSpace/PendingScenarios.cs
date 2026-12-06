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
        // confidence-score.feature: S11 asks the examples of an API from the observed traffic (ProposeTrafficExamples,
        // TrafficCandidates of Test design; its steps are those of unstable-and-masked-fields): not ported yet. The
        // other ten scenarios run through RetrieveProposal.
        "S11_Un exemple tiré du trafic a un score qui pèse chaque valeur reçue, celle masquée à compléter comprise",

        // api-ownership.feature: the scenarios that generate examples or send a contract file
        // wait for EP-011 (design/GenerateExamples) / proposal stack. S10 lists the APIs, then generates.
        "S2_payments-team ne propose pas d'exemples pour l'API de shipping-team",
        "S3_Une API commune se modifie par toutes les équipes",
        "S7_Un fichier envoyé ou des scénarios d'une API d'une autre équipe ne donnent pas d'exemples",
        "S8_Le fichier d'une API que Microcks ne connaît pas reste celui de l'équipe",
        "S10_Une API importée d'un dépôt Azure DevOps appartient à l'équipe liée à son organisation",

        // api-owner-unknown.feature: S1 generates examples and sends a file (waits for EP-011 / proposal stack).
        "S1_L'API d'un importeur dont le dernier import a échoué a un propriétaire inconnu et ne se modifie pas",

        // contract-compatibility.feature: the Java steps run AuditContracts in the Background, then the preview of the
        // correction (PreviewContractCorrectionHandler -> CorrectContract -> ClassifyCompatibility), and S8 opens the pull
        // request (OpenContractCorrectionPullRequestHandler). The audit and the correction are ported (EP-010-S02, S04); the
        // preview and the pull request are not (EP-011-S13 #312): until they are, the nine scenarios wait, and the
        // verdicts of diff.classifier v1 on the real reader are checked by ContractCompatibilityReferenceTests.
        "S1_Retirer une valeur d'enum est cassant et appelle une version majeure",
        "S2_Rendre un champ de requête facultatif est compatible",
        "S3_Ajouter une valeur d'enum dans une réponse est risqué pour les clients",
        "S4_Une propriété requise ajoutée à la requête est un seul changement, cassant",
        "S5_Une opération retirée est un seul changement, sans le détail de ses champs",
        "S6_Une forme inchangée appelle une version de correctif",
        "S7_Une version non numérotée n'a pas de suggestion",
        "S9_Un contrat trop grand pour être comparé est signalé non classé, sans bloquer la prévisualisation",
        "S8_La pull request reprend la compatibilité que la prévisualisation montre",

        // contract-correction.feature: the correction itself is ported (CorrectContractUseCase, EP-010-S04); the
        // scenarios whose steps read the preview (diff, branch, deliverable, delivery checks) or open the pull request
        // wait for PreviewContractCorrection and OpenContractCorrectionPullRequest (EP-011-S13 #312). S8 (isolation) and
        // S10_Un contrat supprimé (error case) need the correction only and run.
        "S1_La référence mal orthographiée est corrigée sur sa seule ligne",
        "S2_La réponse d'erreur ajoutée laisse les commentaires à l'identique",
        "S3_Les extensions et les références restent inchangées",
        "S4_Un constat que Foundry ne sait pas corriger est laissé tel quel, avec sa raison",
        "S5_Un contrat modifié depuis l'audit n'est pas corrigé à l'aveugle",
        "S6_La pull request de la correction part dans le dépôt d'où vient le contrat",
        "S10_La pull request de la correction est tracée au journal avec son auteur et son adresse",
        "S11_Une pull request refusée ne laisse aucune trace au journal",
        "S7_Un contrat lu dans Microcks se prévisualise mais n'est jamais écrit",
        "S9_Un dépôt que la configuration de l'équipe n'autorise pas ne reçoit rien",
        "S11_Un contrat modifié entre la prévisualisation et la pull request n'est pas livré",
        "S9_La prévisualisation montre les contrôles avant ouverture, lus sur le contrat corrigé",
        "S10_Un contrôle en échec sur le contrat corrigé refuse la pull request",
        "S12_Les jetons d'exemple que le contrat montre déjà ne bloquent pas sa correction",

        // traffic-reception.feature: these four open the traffic candidates of an API through Test design
        // (ListTrafficCandidates, ProposeTrafficExamples, ListTeamContracts, the contract reader) and Proposal and
        // decision (SubmitProposal, RetrieveProposal), with Team context's owner of a repository and the generation
        // settings. The reception itself (EP-012-S01) is ported and its other scenarios run; these wait for the
        // stories that port Test design's traffic candidates and the proposal.
        "S4_Les échanges reçus deviennent des candidats rattachés à leur opération sans trafic brut dans le fichier proposé",
        "S5_Une API d'une autre équipe a ses candidats montrés avec son équipe, jamais proposés ; une API commune se propose",
        "S8_Une API du dépôt lié à l'équipe est la sienne : ses candidats viennent de son dépôt, sans avertissement",
        "S9_Ouvrir les candidats d'une API que le trafic n'a pas atteinte est refusé",

        // har-import.feature: S6 and S11 open Test design's traffic candidates (TrafficCandidates, TrafficFlows) and the
        // proposal (ProposeTrafficExamples, SubmitProposal), not ported yet; the other eleven run.
        "S6_Les échanges importés deviennent des candidats d'API Pastry 2.0, comme ceux de l'OTLP",
        "S11_Le HAR d'une API d'une autre équipe donne des candidats, mais leur proposition est refusée",

        // nominal-examples-zip.feature: S2 accepts, approves and downloads and S3 approves (AcceptItem, ApproveProposal);
        // S1 and S4 run. EP-011-S11 proposal half (M4).
        "S2_Karim télécharge l'archive des exemples une fois la proposition approuvée",
        "S3_Karim est refusé quand il approuve alors qu'un exemple attend une décision",

        // pipeline-generation.feature: every When chains InspectContract, GenerateExamples, CheckDelivery (proposal half),
        // ReportOperationCoverage and ExportDelivery. EP-011-S11 proposal half (M4).
        "S1_Karim obtient la génération et le rapport de couverture par opération sans ouvrir l'IHM",
        "S2_Le pipeline de Karim échoue en nommant le contrôle quand un fichier APIExamples produit est invalide",
        "S3_Le pipeline de Karim réussit sur des artefacts valides malgré une implémentation non conforme",

        // languages.feature: S1 prepares the pull request description (PreparePullRequestDescription) and S2 accepts and
        // approves (AcceptItem, ApproveProposal); S3 runs. EP-011-S11 proposal half (M4).
        "S1_Karim prépare une description de PR dans la langue de son équipe",
        "S2_Claire et Karim lisent le même message chacun dans sa langue",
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
