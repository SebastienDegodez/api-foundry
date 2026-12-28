// Bindings of contract-scoring.feature, on the state of ContractScoreSteps: the scorings to do are kept in the files the replicas
// share, a pass of the catalogue plans them, and each minute does those that are due. A stop of Foundry is a cancellation at the
// store of the scores, before or after it writes.
using System.Globalization;
using Foundry.Application.ContractScores;
using Foundry.Application.Shared;
using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractScores;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Reqnroll;

namespace Foundry.UnitTest.ContractScores;

public sealed partial class ContractScoreSteps
{
    private readonly List<string> tried = [];
    private ScoringViewModel? scoring;

    [Given(@"^une passe du catalogue voit les contrats le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    [When(@"^une passe du catalogue voit les contrats le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public async Task APassThatPlans(string day, string time)
    {
        await KeepAsync(At(day, time));
        await PlanAsync(At(day, time));
    }

    [When(@"^une passe du catalogue le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public Task TheNextPass(string day, string time) => APass(day, time);

    [When(@"^les contrats sont relus le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    [Given(@"^les contrats sont relus le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public Task TheContractsAreRead(string day, string time) => KeepAsync(At(day, time));

    [Given(@"^les notes dues sont faites le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    [When(@"^les notes dues sont faites le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public Task TheScoringsDue(string day, string time) => RunAsync(At(day, time), scores);

    [Given(@"^les notes dues sont faites chaque minute le (\d{4}-\d{2}-\d{2}), de (\d{2}:\d{2}) à (\d{2}:\d{2})$")]
    [When(@"^les notes dues sont faites chaque minute le (\d{4}-\d{2}-\d{2}), de (\d{2}:\d{2}) à (\d{2}:\d{2})$")]
    public Task EachMinute(string day, string from, string to) => EachMinuteAsync(At(day, from), At(day, to), scores);

    [When(@"^les notes dues sont faites chaque minute le (\d{4}-\d{2}-\d{2}), de (\d{2}:\d{2}) à (\d{2}:\d{2}), sans pouvoir relire les notes gardées$")]
    public Task EachMinuteWithoutTheScores(string day, string from, string to) => EachMinuteAsync(At(day, from), At(day, to), new UnreadStore(scores));

    [When(@"^les notes dues sont faites chaque minute le (\d{4}-\d{2}-\d{2}), de (\d{2}:\d{2}) à (\d{2}:\d{2}), sans qu'aucune note gardée ne se retrouve$")]
    public Task EachMinuteAndTheScoresAreLost(string day, string from, string to) => EachMinuteAsync(At(day, from), At(day, to), new ForgetfulStore(scores));

    private async Task EachMinuteAsync(DateTimeOffset from, DateTimeOffset to, IScoreStoreGateway store)
    {
        for (var at = from; at <= to; at = at.AddMinutes(1))
        {
            if (await Record.ExceptionAsync(() => RunAsync(at, store)) is not null)
            {
                tried.Add(at.ToString("HH:mm", CultureInfo.InvariantCulture));
            }
        }
    }

    [Given(@"^la note de (.+ API) avait échoué avec la grille précédente$")]
    public async Task FailedByTheFormerGrid(string api)
    {
        var known = Assert.IsType<ScoringTask>(await tasks.OfAsync(new ApiName(api), Stop));
        Assert.Equal(ScoringState.Failed, known.Progress.State);
        await tasks.WriteAsync(known with { Subject = known.Subject with { GridVersion = known.Subject.GridVersion - 1 } }, Stop);
    }

    [When(@"^\S+, lecteur de (\S+), relance la note de (.+) le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public Task AReaderRestarts(string team, string api, string day, string time) => RestartAsync(api, SignedInUser.ReaderOf(team), At(day, time));

    [Then(@"^\S+, lecteur de (\S+), ne peut pas relancer la note de (.+)$")]
    public async Task AReaderMayNotRestart(string team, string api) =>
        Assert.Equal(new ScoringViewModel("1.0", "failed", false), await ScoringAsync(api, SignedInUser.ReaderOf(team)));

    [Given(@"^une passe du catalogue le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2}), où Foundry s'arrête (avant de|juste après avoir) gard(?:er|é) la note$")]
    public Task AStoppedPass(string day, string time, string moment) => StoppedPassesAsync(1, At(day, time), kept: moment != "avant de");

    [Given(@"^(\d+) passes du catalogue le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2}), où Foundry s'arrête avant de garder la note$")]
    public Task StoppedPasses(int count, string day, string time) => StoppedPassesAsync(count, At(day, time), kept: false);

    [Given("^la tâche de (.+ API) est perdue$")]
    public void TheTaskIsLost(string api) => File.Delete(FileOf(ScoringTaskStore.Folder, api));

    [Given("^la tâche de (.+ API) est illisible$")]
    public void TheTaskIsUnreadable(string api) => File.WriteAllText(FileOf(ScoringTaskStore.Folder, api), "{");

    [Given("^la note de (.+ API) est perdue$")]
    public void TheScoreIsLost(string api) => File.Delete(FileOf(ScoreStore.Folder, api));

    [When(@"^\S+, de (\S+), relance la note de (.+) le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public Task SomeoneRestarts(string team, string api, string day, string time) => RestartAsync(api, SignedInUser.MemberOf(team), At(day, time));

    [When("^un partenaire relance la note de (.+)$")]
    public async Task APartnerRestarts(string api) => refusal = await Record.ExceptionAsync(() => RestartAsync(api, PartnerUser.Of("acme-retail"), DateTimeOffset.UnixEpoch));

    [When(@"^\S+, de (\S+), lit où en est la note de (.+)$")]
    public async Task SomeoneReadsTheState(string team, string api) => scoring = await ScoringAsync(api, SignedInUser.MemberOf(team));

    [When("^un partenaire lit où en est la note de (.+)$")]
    public async Task APartnerReadsTheState(string api) => refusal = await Record.ExceptionAsync(() => ScoringAsync(api, PartnerUser.Of("acme-retail")));

    [Then("^il ne lit aucun état$")]
    public void NoState() => Assert.Null(scoring);

    [Then(@"^\S+, de (\S+), lit que la note de (.+ API) (\S+) est (à faire|réalisée|terminée|en échec)$")]
    public async Task TheState(string team, string api, string version, string state)
    {
        var read = await ScoringAsync(api, SignedInUser.MemberOf(team));
        Assert.Equal((version, state switch { "à faire" => "to-do", "réalisée" => "done", "terminée" => "verified", _ => "failed" }), (read?.Version, read?.State));
    }

    [Then(@"^\S+, de (\S+), (peut|ne peut pas) relancer la note de (.+)$")]
    public async Task MayRestart(string team, string may, string api) =>
        Assert.Equal(new ScoringViewModel("1.0", "failed", may == "peut"), await ScoringAsync(api, SignedInUser.MemberOf(team)));

    [Then("^les calculs ont été essayés à (.+)$")]
    public void TriedAt(string times) => Assert.Equal(times.Split(", "), tried);

    [Then("^un seul calcul a été fait$")]
    public void OneScoring() => Assert.Equal(1, readings.Count);

    [Then(@"^(\d+) calculs ont été faits$")]
    public void AsManyScorings(int count) => Assert.Equal(count, readings.Count);

    [Then("^la note a bougé une seule fois$")]
    public void OneMove() => Assert.Single(Read.Moves);

    private Task PlanAsync(DateTimeOffset at) =>
        new PlanScoringsUseCase(Published(), tasks, scores, new InstanceClock { Now = at }).HandleAsync(new PlanScoringsCommand(PassId.New()), Stop);

    private Task RunAsync(DateTimeOffset at, IScoreStoreGateway store) =>
        new RunScoringsUseCase(Published(), tasks, readings, store, new InstanceClock { Now = at }).HandleAsync(new RunScoringsCommand(PassId.New()), Stop);

    private async Task StoppedPassesAsync(int count, DateTimeOffset at, bool kept)
    {
        await KeepAsync(at);
        for (var pass = 0; pass < count; pass++)
        {
            await PlanAsync(at);
            await Assert.ThrowsAsync<OperationCanceledException>(() => RunAsync(at, new StoppedStore(scores, kept)));
        }
    }

    private Task RestartAsync(string api, IUserAuthorization person, DateTimeOffset at) =>
        new RestartScoringUseCase(tasks, Readers(), new InstanceClock { Now = at }, person).HandleAsync(new RestartScoringCommand(ScoringId.New(), new ApiName(api)), Stop);

    private Task<ScoringViewModel?> ScoringAsync(string api, IUserAuthorization person) =>
        new ReadScoringUseCase(tasks, Readers(), Published(), person).HandleAsync(new ReadScoringQuery(new ApiName(api)), Stop);

    /// <summary>The one document of a folder of the shared state, that of this API, the only one of its scenario.</summary>
    private string FileOf(string folder, string api)
    {
        var file = Assert.Single(shared.GetFiles("*.json", SearchOption.AllDirectories), one => one.Directory!.Name == folder);
        Assert.Contains(api, File.ReadAllText(file.FullName), StringComparison.Ordinal);
        return file.FullName;
    }

    /// <summary>The real store, whose scores cannot be read for a while.</summary>
    private sealed class UnreadStore(ScoreStore scores) : IScoreStoreGateway
    {
        public Task<ScoreHistory?> OfAsync(ApiName api, CancellationToken cancellationToken) => throw new IOException("out of reach");

        public Task<IReadOnlyList<KeptScore>> LastOfAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken) => scores.LastOfAsync(apis, cancellationToken);

        public Task WriteAsync(ScoreHistory history, CancellationToken cancellationToken) => scores.WriteAsync(history, cancellationToken);
    }

    /// <summary>The real store, whose documents are none once written: a later version of Foundry wrote them, or they are damaged each time.</summary>
    private sealed class ForgetfulStore(ScoreStore scores) : IScoreStoreGateway
    {
        public Task<ScoreHistory?> OfAsync(ApiName api, CancellationToken cancellationToken) => Task.FromResult<ScoreHistory?>(null);

        public Task<IReadOnlyList<KeptScore>> LastOfAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken) => scores.LastOfAsync(apis, cancellationToken);

        public Task WriteAsync(ScoreHistory history, CancellationToken cancellationToken) => scores.WriteAsync(history, cancellationToken);
    }

    /// <summary>The real store of an instance that stops while it keeps a score.</summary>
    private sealed class StoppedStore(ScoreStore scores, bool kept) : IScoreStoreGateway
    {
        public Task<ScoreHistory?> OfAsync(ApiName api, CancellationToken cancellationToken) => scores.OfAsync(api, cancellationToken);

        public Task<IReadOnlyList<KeptScore>> LastOfAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken) => scores.LastOfAsync(apis, cancellationToken);

        public async Task WriteAsync(ScoreHistory history, CancellationToken cancellationToken)
        {
            if (kept)
            {
                await scores.WriteAsync(history, cancellationToken);
            }

            throw new OperationCanceledException("Foundry stops.");
        }
    }
}
