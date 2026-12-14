// Bindings of confidence-score.feature: every scenario enters through RetrieveProposalUseCase, the query the Review screen
// and "foundry review list" both call (E5.4), with an in-memory proposal store and the team folders' config.yaml texts in
// memory, read by Team context's RetrieveConfidenceThresholdUseCase as in production. Every example is an example of GET
// /pastries/{name}.
using System.Globalization;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.Proposal;
using Reqnroll;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.ConfidenceScore;

[Binding]
public sealed class ConfidenceScoreSteps
{
    private const string Unreadable = "<unreadable>";

    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ProposalId Pastry = new("api-pastry-2.0");
    private static readonly OperationKey Operation = new("GET /pastries/{name}");

    private readonly InMemoryProposalRepository proposals = new();
    private readonly Dictionary<TeamSpaceId, string> configurations = [];
    private readonly SubmitProposalUseCase submitProposal;
    private readonly RetrieveProposalUseCase retrieveProposal;
    private readonly CorrectItemUseCase correctItem;

    private readonly Dictionary<string, List<ValueDraft>> proposed = [];
    private bool submittedAlready;
    private ProposalReviewViewModel? review;

    public ConfidenceScoreSteps()
    {
        submitProposal = new SubmitProposalUseCase(proposals);
        var retrieveThreshold = new RetrieveConfidenceThresholdUseCase(new ConfigurationTexts(configurations));
        retrieveProposal = new RetrieveProposalUseCase(proposals,
            new Thresholds(teamSpace => retrieveThreshold.Retrieve(teamSpace)));
        correctItem = new CorrectItemUseCase(proposals, proposals, new InMemoryDecisionJournal(),
            new CorrectionSourcesDouble(new FixedDecisionClock(), new ExampleEditing(new NoFindings(), new UnchangedFiles())), new CorrectionEvents());
    }

    [Given(@"^la revue de « API Pastry 2.0 » propose « ([^»]+) » avec les valeurs :$")]
    public void TheReviewProposes(string example, Reqnroll.DataTable values) =>
        proposed[example] = [.. values.Rows.Select(row => new ValueDraft(row["chemin"], "\"" + row["chemin"] + "\"", row["origine"]))];

    [Given(@"^la revue de « API Pastry 2.0 » propose « ([^»]+) » sans valeur tracée$")]
    public void TheReviewProposesWithoutValues(string example) => proposed[example] = [];

    [Given(@"^le fichier « \.foundry/config\.yaml » de l'équipe de Claire fixe « ([^»]+) »$")]
    public void ClaireSTeamSets(string line) => configurations[Payments] = "seed: 4211\n" + line + "\n";

    [Given(@"^le fichier « \.foundry/config\.yaml » de l'équipe « ([^»]+) » fixe « ([^»]+) »$")]
    public void AnotherTeamSets(string teamSpace, string line) => configurations[new TeamSpaceId(teamSpace)] = "seed: 4211\n" + line + "\n";

    [Given(@"^le fichier « \.foundry/config\.yaml » de l'équipe de Claire ne se lit pas$")]
    public void ClaireSConfigurationCannotBeRead() => configurations[Payments] = Unreadable;

    [When(@"^l'équipe de Claire écrit « ([^»]+) » dans « \.foundry/config\.yaml »$")]
    public void ClaireSTeamWrites(string line) => configurations[Payments] = "seed: 4211\n" + line + "\n";

    [Given(@"^Claire a remplacé « ([^»]+) » de « ([^»]+) » par « ([^»]+) »$")]
    public async Task ClaireCorrected(string path, string example, string value)
    {
        await Submitted();
        await correctItem.HandleAsync(new CorrectItemCommand(Pastry, Payments, Key(example), new Reviewer("Claire"), new Correction(path, value)),
            TestContext.Current.CancellationToken);
    }

    [When(@"^Claire ouvre la revue$")]
    public async Task ClaireOpensTheReview()
    {
        await Submitted();
        review = await retrieveProposal.HandleAsync(new RetrieveProposalQuery(Pastry, Payments), TestContext.Current.CancellationToken);
    }

    [Then(@"^le score de « ([^»]+) » est (\d\.\d{2})$")]
    public void TheScoreIs(string example, string score) =>
        Assert.Equal(score, Plain(Item(example).Confidence.Score()));

    [Then(@"^le détail du score de « ([^»]+) » est :$")]
    public void TheDetailIs(string example, Reqnroll.DataTable expected)
    {
        var confidence = Item(example).Confidence;
        var shares = confidence.Shares.Select(share => new[]
        {
            share.Kind.Text(),
            share.Values.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Plain(share.Kind.Weight()),
            Plain(confidence.Contribution(share)),
        }).ToList();
        Assert.Equal(Plain(confidence.Score()!.Value), Plain(confidence.Contributions().Aggregate(0m, (sum, part) => sum + part)));
        Assert.Equal(
            [.. expected.Rows.Select(row => new[] { row["origine"], row["valeurs"], row["poids"], row["contribution"] })],
            shares);
    }

    [Then(@"^le seuil de la revue est (\d\.\d{2})$")]
    public void TheThresholdIs(string threshold) => Assert.Equal(decimal.Parse(threshold, NumberStyles.Float, CultureInfo.InvariantCulture), review!.Threshold);

    [Then(@"^« ([^»]+) » est marqué sous le seuil$")]
    public void IsBelowTheThreshold(string example) => Assert.True(Item(example).BelowThreshold, example + " sous le seuil");

    [Then(@"^« ([^»]+) » n'est pas marqué sous le seuil$")]
    public void IsNotBelowTheThreshold(string example) => Assert.False(Item(example).BelowThreshold, example + " pas sous le seuil");

    [Then(@"^« ([^»]+) » n'a pas de score$")]
    public void HasNoScore(string example)
    {
        Assert.Null(Item(example).Confidence.Score());
        Assert.Empty(Item(example).Confidence.Shares);
    }

    [Then(@"^le seuil de la revue est signalé invalide$")]
    public void TheThresholdIsInvalid() => Assert.True(review!.ThresholdInvalid, "seuil invalide");

    [Then(@"^le seuil de la revue n'est pas signalé invalide$")]
    public void TheThresholdIsValid() => Assert.False(review!.ThresholdInvalid, "seuil valide");

    private static string Plain(decimal? value) => value!.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private async Task Submitted()
    {
        if (submittedAlready)
        {
            return;
        }

        submittedAlready = true;
        await submitProposal.HandleAsync(new SubmitProposalCommand(Pastry.Value, Payments, "API Pastry", "2.0", Pastry.Value,
            [new SubmittedFile("examples/" + Pastry.Value + ".examples.yaml", "")],
            [.. proposed.Select(example => new ReviewItemDraft(Operation, example.Key, "boundary-values", null, [.. example.Value], []))]), TestContext.Current.CancellationToken);
    }

    private ProposalReviewViewModel.Item Item(string example) =>
        review!.Items.First(item => item.Key == Key(example));

    private static ReviewItemKey Key(string example) => new(Operation, new ItemName(example));

    private sealed class Thresholds(Func<TeamSpaceId, ConfidenceThresholdSetting> setting) : IConfidenceThresholds
    {
        public ReviewThreshold Of(TeamSpaceId teamSpaceId)
        {
            var read = setting(teamSpaceId);
            return new ReviewThreshold(read.Threshold.Value, read.Valid);
        }

        public ValueTask<ReviewThreshold> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Of(teamSpaceId));
    }

    private sealed class NoFindings : IValueConformance
    {
        public ConformanceFindings Judge(ProposedDelivery delivery, ReviewItemKey key, ValueEdit edit) => ConformanceFindings.None();
    }

    private sealed class UnchangedFiles : IExampleCorrector
    {
        public ProposedFiles Corrected(ProposedFiles files, ReviewItemKey key, Correction correction) => files;
    }

    /// <summary>The <c>config.yaml</c> texts of the team folders, by team space.</summary>
    private sealed class ConfigurationTexts(Dictionary<TeamSpaceId, string> texts) : ITeamFolderFilesGateway
    {
        public ValueTask<string?> DictionaryTextAsync(TeamSpaceId teamSpaceId, DictionaryName dictionary, CancellationToken cancellationToken) =>
            ValueTask.FromResult(DictionaryText(teamSpaceId, dictionary));

        public string? DictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) => null;

        public ValueTask<string?> ConfigurationTextOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ConfigurationTextOf(teamSpaceId));

        public string? ConfigurationTextOf(TeamSpaceId teamSpaceId) =>
            ConfigurationUnreadable(teamSpaceId) ? null : texts.GetValueOrDefault(teamSpaceId);

        public ValueTask<bool> ConfigurationUnreadableAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ConfigurationUnreadable(teamSpaceId));

        public bool ConfigurationUnreadable(TeamSpaceId teamSpaceId) => texts.GetValueOrDefault(teamSpaceId) == Unreadable;

        public ValueTask<TeamDictionary> ReadDictionaryAsync(DictionaryName dictionary, string text, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ReadDictionary(dictionary, text));

        public TeamDictionary ReadDictionary(DictionaryName dictionary, string text) =>
            throw new NotSupportedException("no dictionary is read to score a review");

        public ValueTask<string?> MemoryTextAsync(TeamSpaceId teamSpaceId, DictionaryName file, CancellationToken cancellationToken) =>
            ValueTask.FromResult(MemoryText(teamSpaceId, file));

        public string? MemoryText(TeamSpaceId teamSpaceId, DictionaryName file) => null;

        public ValueTask<ConfiguredSettings> ReadConfigurationAsync(string text, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ReadConfiguration(text));

        public ConfiguredSettings ReadConfiguration(string text) => ConfiguredSettings.Unread();
    }
}
