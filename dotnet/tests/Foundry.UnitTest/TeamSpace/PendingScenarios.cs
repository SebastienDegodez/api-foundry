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

        // contract-compatibility.feature: S8 opens the pull request of the preview (OpenContractCorrectionPullRequestHandler),
        // which waits for the pull request side (M4: PullRequestForge, OpenPullRequest); the eight others run through
        // PreviewContractCorrection.
        "S8_La pull request reprend la compatibilité que la prévisualisation montre",

        // contract-correction.feature: the scenarios that open the pull request of the correction (the forge, its
        // journal, the digest the person previewed, the checks that refuse it) wait for the pull request side (M4:
        // PullRequestForge, OpenPullRequest, OpenContractCorrectionPullRequest); the preview, the isolation and the
        // refusals of the correction run.
        "S6_La pull request de la correction part dans le dépôt d'où vient le contrat",
        "S10_La pull request de la correction est tracée au journal avec son auteur et son adresse",
        "S11_Une pull request refusée ne laisse aucune trace au journal",
        "S7_Un contrat lu dans Microcks se prévisualise mais n'est jamais écrit",
        "S9_Un dépôt que la configuration de l'équipe n'autorise pas ne reçoit rien",
        "S11_Un contrat modifié entre la prévisualisation et la pull request n'est pas livré",
        "S10_Un contrôle en échec sur le contrat corrigé refuse la pull request",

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

        // delivery-preview.feature: S2 and S4 check that no examples archive is produced (DownloadExamplesArchive,
        // ExamplesArchive and IArchiveWriter, not ported yet); S1 and S3 run.
        "S2_Claire est bloquée quand un fichier APIExamples contient une propriété inconnue",
        "S4_Claire quitte la prévisualisation sans valider et rien n'est produit",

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
