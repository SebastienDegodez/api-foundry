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

        // review-decisions.feature: S1 to S4 read the decision journal through the query ListDecisions (DecisionEntry,
        // DecisionHistory), which the decision journal story ports (EP-013-S03 #286); S5 runs.
        "S1_Claire accepte « Millefeuille found » en un clic",
        "S2_Claire corrige le prix de « Price at minimum » de 0.01 à 0.10",
        "S3_L'exemple corrigé est accepté et l'exemple rejeté avec son motif ne part pas",
        "S4_Une valeur que l'exemple ne porte pas ne se corrige pas",

        // example-editor.feature: S1 checks what the correction teaches the team memory (its double RecordedMemoryJournal
        // comes with the team memory story) and S2 also reads the decision journal (ListDecisions, EP-013-S03 #286); S3 runs.
        "S1_Le prix passé de 0.01 à 0.10 passe la validation et l'exemple corrigé s'accepte",
        "S2_La taille XL est refusée en direct, hors de l'enum S, M, L",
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
