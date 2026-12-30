// Bindings of disabled-techniques.feature: every scenario enters through ProposeContractExamplesUseCase with the catalogue
// Foundry loads at start-up, and reads the proposal under review. Scenario names start with their number (S1_, S2_).
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.BoundariesPartitions;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;

namespace Foundry.UnitTest.DisabledTechniques;

[Binding]
[Scope(Feature = "Dire qu'une technique est désactivée par l'équipe")]
public sealed class DisabledTechniquesSteps
{
    private static readonly ProposalId Proposal = new("proposal-1170");
    private const string SuccessStatus = "200";
    private const string ValidationErrorStatus = "400";

    private static readonly Dictionary<string, Technique> Techniques = new()
    {
        ["valeurs limites"] = Technique.BoundaryValues,
        ["nominal"] = Technique.Nominal,
    };

    private readonly InMemoryProposalRepository proposals = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryTeamFolder folder = new();
    private TeamSpaceId teamSpace = new("default");

    [Given(@"^l'espace « ([^»]+) » qui a désactivé « ([^»]+) »$")]
    public void ASpaceThatSwitchedOff(string space, string algorithm)
    {
        Seeded(space);
        folder.SwitchOff(teamSpace, algorithm);
    }

    [Given(@"^l'espace « ([^»]+) » qui n'a rien désactivé$")]
    public void ASpaceThatSwitchedNothingOff(string space) => Seeded(space);

    [Given(@"^un contrat dont une opération déclare une réponse de succès, une réponse d'erreur de validation et un champ « ([^»]+) » entre ([\d.]+) et ([\d.]+)$")]
    public void AContract(string field, string minimum, string maximum) =>
        contractReader.Prepare(
            ShopContractMother.Document.Name,
            ShopContractMother.WithField(field, ShopContractMother.NumberBetween(minimum, maximum), SuccessStatus, ValidationErrorStatus));

    [When(@"^Inès demande des exemples « ([^»]+) » et « ([^»]+) »$")]
    public async Task InesAsksForExamples(string first, string second)
    {
        var catalog = new LoadAlgorithmCatalogUseCase(InMemoryAlgorithmDeclarations.OfTheCore()).Handle(new LoadAlgorithmCatalogQuery());
        var generateExamples = ContractExampleProposals.Of(
            new TeamGenerationSettings(new TeamSpaceSettings(folder, new NoTeamAiChoices())),
            contractReader,
            new RecordingApiExamplesWriter(),
            catalog,
            new SeededDrawSource());
        await generateExamples
            .HandleAsync(new GenerateExamplesQuery(Proposal.Value, teamSpace, ShopContractMother.Document, [Techniques[first], Techniques[second]]), TestContext.Current.CancellationToken)
            .SubmittedIn(proposals, TestContext.Current.CancellationToken);
    }

    // S1_Inès lit dans la proposition que « valeurs limites » n'a pas tourné
    [Then(@"^la proposition contient les exemples nominaux$")]
    public async Task TheProposalHoldsTheNominalExamples()
    {
        var review = await CurrentReview();
        Assert.NotEmpty(review.Items);
        Assert.All(review.Items, item => Assert.Equal(Technique.Nominal.Text, item.Technique));
    }

    [Then(@"^elle dit que « ([^»]+) » n'a pas tourné, car l'équipe l'a désactivée$")]
    public async Task ItSaysTheTechniqueDidNotRun(string technique)
    {
        var review = await CurrentReview();
        Assert.Equal([new ProposalNote("DisabledTechnique", [Techniques[technique].Text])], review.Notes);
    }

    // S2_Inès ne lit rien de plus quand son équipe n'a rien désactivé
    [Then(@"^la proposition ne dit d'aucune technique qu'elle a été écartée$")]
    public async Task NoTechniqueIsSaidLeftOut()
    {
        var review = await CurrentReview();
        Assert.NotEmpty(review.Items);
        Assert.DoesNotContain(review.Notes, note => note.Reason == "DisabledTechnique");
    }

    private void Seeded(string space)
    {
        teamSpace = new TeamSpaceId(space);
        folder.Configure(teamSpace, "4211");
    }

    private async Task<ProposalReviewViewModel> CurrentReview() =>
        await new RetrieveProposalUseCase(proposals, Contributor.OfTheTeam)
            .HandleAsync(new RetrieveProposalQuery(Proposal, teamSpace), TestContext.Current.CancellationToken);
}
