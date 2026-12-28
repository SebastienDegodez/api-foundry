// Bindings of state-storage.feature for the team context and the AI (#617, AC-01, AC-04): one start builds the memory
// journal, the AI usage journal and the AI outputs from its settings, as the composition root does
// (TeamSpaceModule.AddTeamSpaceModule, AiModule.AddAiModule), over the decisions directory, the team spaces directory
// and the SQLite database of the scenario. The memory is read through RetrieveTeamMemory, with the values it discarded for
// good, and a value is discarded through DiscardLearnedValue; the AI usage is read through ListAiUsage; the AI outputs
// through their gateway, as the generation reads them. A start in sqlite mode is given a decisions directory of its own
// each time: what it reads after a start can only come from the database.
using Foundry.UnitTest.Authorization;
using System.Globalization;
using System.Text.Json;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Ai;
using Foundry.Infrastructure.TeamContext;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;

namespace Foundry.UnitTest.StateStorage;

public sealed partial class StateStorageSteps
{
    private const string Learned = "« ([a-z.]+) = ([A-Z0-9]+) »";
    private const string Model = "gpt-4o-mini";
    private const string Skill = "gap-filling";

    private static readonly AiProvider OpenAi = new("openai");

    /// <summary>The time from which the administrator reads the AI usage.</summary>
    private static readonly DateTimeOffset UsageSince = At("2026-01-01", "00:00");

    /// <summary>The print of the operation the AI answered about: 64 « a ».</summary>
    private static readonly string Digest = new('a', 64);

    /// <summary>The settings of the start of each mode of an AC-04 example of the team context and the AI.</summary>
    private readonly Dictionary<string, Dictionary<string, string?>> contextModes = [];

    [Given("^la mémoire de ([a-z-]+) qui propose " + Learned + " et " + Learned + ", chacune confirmée dans ([0-9]+) propositions$")]
    public async Task TheMemoryProposes(string teamSpace, string field, string value, string otherField, string otherValue, int proposals)
    {
        team = new TeamSpaceId(teamSpace);
        var memory = StartTeamContext(settings).Memory;
        await ConfirmAsync(memory, field, value, "Inès", proposals);
        await ConfirmAsync(memory, otherField, otherValue, "Inès", proposals);
    }

    [Given("^Inès qui écarte pour de bon " + Learned + " le " + Date + " à " + Time + "$")]
    public async Task InesDiscardsForGood(string field, string value, string date, string time)
    {
        clock.Set(At(date, time));
        var context = StartTeamContext(settings);
        await new DiscardLearnedValueUseCase(context.Memory, context.Folder, Contributor.OfTheTeam).HandleAsync(new DiscardLearnedValueCommand(team, field, value, Ines.Name), CancellationToken.None);
    }

    [Then("^la mémoire de ([a-z-]+) propose " + Learned + " et plus " + Learned + "$")]
    public async Task TheMemoryProposesOnly(string teamSpace, string field, string value, string discardedField, string discardedValue)
    {
        var context = StartTeamContext(settings);
        var proposed = (await new RetrieveTeamMemoryUseCase(context.Memory, context.Folder, Contributor.OfTheTeam).HandleAsync(new RetrieveTeamMemoryQuery(new TeamSpaceId(teamSpace)), CancellationToken.None)).Proposed;

        Assert.Equal([field + " = " + value], proposed.Select(shown => shown.Field + " = " + shown.Value));
        Assert.DoesNotContain(discardedField + " = " + discardedValue, proposed.Select(shown => shown.Field + " = " + shown.Value));
    }

    [Then("^le répertoire des décisions ne garde aucun fichier$")]
    public void TheDecisionsDirectoryKeepsNoFile() =>
        Assert.Empty(Directory.Exists(DecisionsDirectory) ? Directory.EnumerateFileSystemEntries(DecisionsDirectory, "*", SearchOption.AllDirectories) : []);

    [Given(Prefix + Learned + " confirmée par (\\S+) dans ([0-9]+) propositions le " + Date + " à " + Time + ", " + Learned
        + " confirmée dans ([0-9]+) propositions puis écartée pour de bon par (\\S+) le " + Date + " à " + Time + "$")]
    public async Task TheSameMemory(string teamSpace, string fileMode, string sqliteMode, string field, string value, string confirmer, int proposals,
        string confirmedDate, string confirmedTime, string discardedField, string discardedValue, int discardedProposals, string discarder,
        string discardedDate, string discardedTime)
    {
        foreach (var context in BothModesOfTheContext(teamSpace, fileMode, sqliteMode))
        {
            clock.Set(At(confirmedDate, confirmedTime));
            await ConfirmAsync(context.Memory, field, value, confirmer, proposals);
            await ConfirmAsync(context.Memory, discardedField, discardedValue, confirmer, discardedProposals);
            clock.Set(At(discardedDate, discardedTime));
            await new DiscardLearnedValueUseCase(context.Memory, context.Folder, Contributor.OfTheTeam)
                .HandleAsync(new DiscardLearnedValueCommand(team, discardedField, discardedValue, discarder), CancellationToken.None);
        }
    }

    [Given(Prefix + "un appel à l'IA le " + Date + " à " + Time + " pour combler les trous de « ([^»]+) » d'([a-z-]+) ([0-9.]+) et un autre le "
        + Date + " à " + Time + " demandé à nouveau$")]
    public async Task TheSameAiUsage(string teamSpace, string fileMode, string sqliteMode, string calledDate, string calledTime, string operation,
        string api, string version, string againDate, string againTime)
    {
        var input = api + " " + version + " " + operation;
        foreach (var context in BothModesOfTheContext(teamSpace, fileMode, sqliteMode))
        {
            clock.Set(At(calledDate, calledTime));
            Assert.True(await context.Usage.RecordAsync(team, new AiCalled(OpenAi, Model, Skill, input, new AiScore(1, 1), AiCallReason.UnwrittenGaps), CancellationToken.None));
            clock.Set(At(againDate, againTime));
            Assert.True(await context.Usage.RecordAsync(team, new AiCalled(OpenAi, Model, Skill, input, new AiScore(1, 1), AiCallReason.RequestedRegeneration), CancellationToken.None));
        }
    }

    [Given(Prefix + "la réponse ([0-9.]+) de l'IA au trou (\\S+) de « ([^»]+) » d'([a-z-]+) ([0-9.]+)$")]
    public async Task TheSameAiOutput(string teamSpace, string fileMode, string sqliteMode, string answer, string path, string operation, string api, string version)
    {
        var answered = new AnsweredOperation(new OperationPrint(new OperationKey(operation), Digest),
            new Dictionary<ValuePath, GapAnswer> { [new ValuePath(path)] = new(answer, ValueOrigin.SuggestedBy(OpenAi, Model)) });
        foreach (var context in BothModesOfTheContext(teamSpace, fileMode, sqliteMode))
        {
            await context.Outputs.UpdateAsync(team, OpenAi, ApiIdentity.Of(api, version), _ => new WrittenAiOutputs([answered]), CancellationToken.None);
        }
    }

    [When(@"^on lit (la mémoire|l'usage de l'IA|les sorties de l'IA) de ([a-z-]+) en mode « (file) » puis en mode « (sqlite) »$")]
    public async Task TheContextIsReadInBothModes(string state, string teamSpace, string fileMode, string sqliteMode)
    {
        var read = new TeamSpaceId(teamSpace);
        readings = [await ContextReadingOfAsync(state, StartTeamContext(contextModes[fileMode]), read), await ContextReadingOfAsync(state, StartTeamContext(contextModes[sqliteMode]), read)];
        nothing = await ContextReadingOfAsync(state, StartTeamContext(SettingsOf(fileMode, database: null, decisions: FreshDirectory())), read);
    }

    /// <summary>A start in the file mode, then a start in the sqlite mode on a new database.</summary>
    private IEnumerable<TeamContextAndAi> BothModesOfTheContext(string teamSpace, string fileMode, string sqliteMode)
    {
        team = new TeamSpaceId(teamSpace);
        contextModes[fileMode] = SettingsOf(fileMode, database: null);
        contextModes[sqliteMode] = SettingsOf(sqliteMode, NewDatabase(applied: true));
        return [StartTeamContext(contextModes[fileMode]), StartTeamContext(contextModes[sqliteMode])];
    }

    /// <summary>
    /// One start of Foundry: the team context and the AI of these settings, as TeamSpaceModule and AiModule register them;
    /// in sqlite mode, on a decisions directory of its own.
    /// </summary>
    private TeamContextAndAi StartTeamContext(Dictionary<string, string?> of)
    {
        var started = new Dictionary<string, string?>(of);
        if (of[StateStorageSetting] == "sqlite" && of != settings)
        {
            started["foundry:decisions:directory"] = FreshDirectory();
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(started).Build();
        var provider = new ServiceCollection().AddSingleton<TimeProvider>(clock).AddTeamSpaceModule(configuration).AddAiModule(configuration).BuildServiceProvider();
        return new TeamContextAndAi(provider.GetRequiredService<IMemoryJournalGateway>(), provider.GetRequiredService<ITeamFolderGateway>(),
            provider.GetRequiredService<IAiUsageJournalGateway>(), provider.GetRequiredService<IAiOutputsGateway>());
    }

    private string FreshDirectory() => Path.Combine(folder, "decisions-" + Guid.NewGuid().ToString("N"));

    /// <summary>What the team space reads of that state: through its use case, or as the generation reads the AI outputs.</summary>
    private static async Task<string> ContextReadingOfAsync(string state, TeamContextAndAi context, TeamSpaceId teamSpace) => state switch
    {
        "la mémoire" => JsonSerializer.Serialize(await new RetrieveTeamMemoryUseCase(context.Memory, context.Folder, Contributor.OfTheTeam).HandleAsync(new RetrieveTeamMemoryQuery(teamSpace), CancellationToken.None))
            + "\ndiscarded " + string.Join(", ", (await context.Memory.MemoryAsync(teamSpace, CancellationToken.None)).Discarded().Select(value => value.Field.Name + " = " + value.Value.Text)),
        "l'usage de l'IA" => JsonSerializer.Serialize(await new ListAiUsageUseCase(context.Usage, Authorization.SignedInUser.Administrator()).ListAsync(new ListAiUsageQuery(UsageSince), CancellationToken.None)),
        _ => string.Join('\n', (await context.Outputs.WrittenAsync(teamSpace, OpenAi, ApiIdentity.Of("acme-payments", "2.3.0"), CancellationToken.None)).Operations.SelectMany(operation =>
            operation.Answers.Select(answer => operation.Print.Operation.Value + " " + operation.Print.Digest + " " + answer.Key.Text + " "
                + answer.Value.Json + " " + answer.Value.Origin.Source))),
    };

    /// <summary>The value confirmed by a correction in each of these proposals, numbered p-1, p-2…</summary>
    private async Task ConfirmAsync(IMemoryJournalGateway memory, string field, string value, string author, int proposals)
    {
        for (var proposal = 1; proposal <= proposals; proposal++)
        {
            await memory.RecordAsync(team, MemoryEntry.Confirmed(LearnedValue.Named(field, value)!, "p-" + proposal.ToString(CultureInfo.InvariantCulture)), author, CancellationToken.None);
        }
    }

    private sealed record TeamContextAndAi(IMemoryJournalGateway Memory, ITeamFolderGateway Folder, IAiUsageJournalGateway Usage, IAiOutputsGateway Outputs);
}
