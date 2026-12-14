using Foundry.Application.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Ai;
using Foundry.Infrastructure.Design;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Ai;

/// <summary>
/// The composition of the AI providers (E4.5): the settings and environment variables bind the engines, the journal and
/// the team's choice; a setting that cannot be used stops the start naming it; nothing is registered over what a test or a
/// host registered first.
/// </summary>
public sealed class AiServicesTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("foundry-ai-services-").FullName;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public async Task WithoutSettingNoEngineIsEnabledAndTheJournalIsEmpty()
    {
        using var provider = Provider([]);

        Assert.Empty(provider.GetRequiredService<IAiEngineGateway>().Enabled());
        Assert.Empty(await provider.GetRequiredService<IAiUsageJournalGateway>().TeamSpacesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public void TheSettingsEnableBothEnginesEachForItsTeamSpaces()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Copilot CLI is run through /bin/sh here");
        using var provider = Provider(new Dictionary<string, string?>
        {
            ["foundry:ai:copilot-cli:command"] = "/bin/sh",
            ["foundry:ai:copilot-cli:model"] = "gpt-4.1",
            ["foundry:ai:copilot-cli:spaces"] = "payments-team, claims-team",
            ["foundry:ai:openai:url"] = "http://localhost:11434/v1",
            ["foundry:ai:openai:model"] = "llama3.1:8b",
            ["foundry:ai:openai:spaces"] = "*",
            ["foundry:ai:openai:timeout"] = "5s",
            ["foundry:ai:openai:concurrent-calls"] = "2",
        });

        var enabled = provider.GetRequiredService<IAiEngineGateway>().Enabled();

        Assert.Equal([new AiProvider("copilot-cli"), new AiProvider("openai")], enabled.Select(engine => engine.Provider));
        Assert.Equal(EnabledSpaces.Only([new TeamSpaceId("payments-team"), new TeamSpaceId("claims-team")]), enabled[0].Spaces);
        Assert.Equal("gpt-4.1", enabled[0].Model);
        Assert.Equal(EnabledSpaces.Every(), enabled[1].Spaces);
        Assert.Equal("llama3.1:8b", enabled[1].Model);
    }

    [Fact]
    public void TheEnvironmentVariablesBindToo()
    {
        using var provider = Provider(new Dictionary<string, string?>
        {
            ["FOUNDRY_AI_OPENAI_URL"] = "https://api.openai.com/v1",
            ["FOUNDRY_AI_OPENAI_MODEL"] = "gpt-4o-mini",
        });

        var openAi = Assert.Single(provider.GetRequiredService<IAiEngineGateway>().Enabled());

        Assert.Equal(new AiProvider("openai"), openAi.Provider);
        Assert.Empty(openAi.Spaces.Named);
        Assert.False(openAi.Spaces.IsEvery(), "the OpenAI-compatible endpoint serves no team space until its spaces are named");
    }

    [Fact]
    public void ASettingThatCannotBeUsedStopsTheStartNamingIt()
    {
        using var provider = Provider(new Dictionary<string, string?>
        {
            ["foundry:ai:openai:url"] = "https://api.openai.com/v1",
            ["foundry:ai:openai:model"] = "gpt 4; rm -rf",
        });

        var refused = Assert.Throws<ArgumentException>(provider.GetRequiredService<IAiEngineGateway>);

        Assert.Contains("foundry.ai.openai.model", refused.Message, StringComparison.Ordinal);
        using var spaces = Provider(new Dictionary<string, string?> { ["foundry:ai:copilot-cli:spaces"] = "Not A Team" });
        Assert.Contains("foundry.ai.copilot-cli.spaces", Assert.Throws<ArgumentException>(spaces.GetRequiredService<IAiEngineGateway>).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("foundry:ai:openai:concurrent-calls", "many", "foundry.ai.openai.concurrent-calls")]
    [InlineData("foundry:ai:openai:timeout", "soon", "foundry.ai.openai.timeout")]
    [InlineData("foundry:ai:copilot-cli:concurrent-runs", "2.5", "foundry.ai.copilot-cli.concurrent-runs")]
    [InlineData("foundry:ai:openai:url", "http://[bad", "foundry.ai.openai.url")]
    public void ASettingThatIsNoNumberNoDurationNoUrlStopsTheStartNamingIt(string key, string value, string name)
    {
        using var provider = Provider(new Dictionary<string, string?>
        {
            ["foundry:ai:openai:url"] = "https://api.openai.com/v1",
            ["foundry:ai:openai:model"] = "gpt-4o-mini",
            [key] = value,
        });

        var refused = Assert.Throws<ArgumentException>(provider.GetRequiredService<IAiEngineGateway>);

        Assert.Contains(name, refused.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("  \n")]
    [InlineData("sk-one\nsk-two")]
    [InlineData("")]
    public async Task AKeyFileThatHoldsNoKeyStopsTheStartCheckNamingTheSetting(string content)
    {
        var keyFile = Path.Combine(directory, "key");
        await File.WriteAllTextAsync(keyFile, content, TestContext.Current.CancellationToken);
        using var provider = Provider(new Dictionary<string, string?>
        {
            ["foundry:ai:openai:url"] = "https://api.openai.com/v1",
            ["foundry:ai:openai:model"] = "gpt-4o-mini",
            ["foundry:ai:openai:key-path"] = keyFile,
        });

        var refused = await Assert.ThrowsAsync<ArgumentException>(() => provider.GetRequiredService<AiStartCheck>().RunAsync(TestContext.Current.CancellationToken));

        Assert.Contains("foundry.ai.openai.key-path", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AKeyFileWithAKeyPassesTheStartCheck()
    {
        var keyFile = Path.Combine(directory, "key");
        await File.WriteAllTextAsync(keyFile, "sk-test", TestContext.Current.CancellationToken);
        using var provider = Provider(new Dictionary<string, string?>
        {
            ["foundry:ai:openai:url"] = "https://api.openai.com/v1",
            ["foundry:ai:openai:model"] = "gpt-4o-mini",
            ["foundry:ai:openai:key-path"] = keyFile,
        });

        await provider.GetRequiredService<AiStartCheck>().RunAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task TheJournalIsKeptUnderTheDecisionsDirectoryAndTheTeamsChoiceIsReadFromItsFolder()
    {
        var teamSpaces = Path.Combine(directory, "team-spaces");
        Directory.CreateDirectory(Path.Combine(teamSpaces, "payments-team", ".foundry"));
        File.WriteAllText(Path.Combine(teamSpaces, "payments-team", ".foundry", "config.yaml"), "ai: openai\n");
        using var provider = Provider(new Dictionary<string, string?>
        {
            ["foundry:decisions:directory"] = Path.Combine(directory, "decisions"),
            ["FOUNDRY_TEAM_SPACES_DIRECTORY"] = teamSpaces,
        });
        var payments = new TeamSpaceId("payments-team");

        var journal = provider.GetRequiredService<IAiUsageJournalGateway>();

        Assert.True(await journal.RecordAsync(payments, new AiCalled(new AiProvider("openai"), "gpt-4o-mini", "gap-filling", "POST /pastry", new AiScore(1, 1)), TestContext.Current.CancellationToken));
        Assert.True(File.Exists(Path.Combine(directory, "decisions", "payments-team", "ai-calls.jsonl")));
        Assert.Equal([payments], await journal.TeamSpacesAsync(TestContext.Current.CancellationToken));
        Assert.Equal(new AiProvider("openai"), await provider.GetRequiredService<ITeamAiChoicesGateway>().AiProviderOfAsync(payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task TheAiOutputsAreKeptUnderTheDecisionsDirectory()
    {
        using var provider = Provider(new Dictionary<string, string?> { ["foundry:decisions:directory"] = Path.Combine(directory, "decisions") });
        var api = ApiIdentity.Of("API Pastry", "2.0");
        var outputs = provider.GetRequiredService<IAiOutputsGateway>();
        var operation = new AnsweredOperation(
            new OperationPrint(new OperationKey("POST /pastry"), new string('a', 64)),
            new Dictionary<ValuePath, GapAnswer> { [new ValuePath("request.body.price")] = new("12.50", ValueOrigin.SuggestedBy(new AiProvider("openai"), "gpt-4o-mini")) });

        await outputs.UpdateAsync(new TeamSpaceId("payments-team"), new AiProvider("openai"), api, _ => new WrittenAiOutputs([operation]), TestContext.Current.CancellationToken);

        Assert.Single((await outputs.WrittenAsync(new TeamSpaceId("payments-team"), new AiProvider("openai"), api, TestContext.Current.CancellationToken)).Operations);
        Assert.Single(Directory.GetFiles(Path.Combine(directory, "decisions", "payments-team", "ai-outputs")));
    }

    [Fact]
    public void WhatAHostRegisteredFirstIsKept()
    {
        var services = new ServiceCollection();
        var own = new FileAiUsageJournal(directory);
        services.AddSingleton<IAiUsageJournalGateway>(own);
        services.AddFoundryAi(new ConfigurationBuilder().Build());
        using var provider = services.BuildServiceProvider();

        Assert.Same(own, provider.GetRequiredService<IAiUsageJournalGateway>());
    }

    private static ServiceProvider Provider(Dictionary<string, string?> settings)
    {
        var services = new ServiceCollection();
        services.AddFoundryAi(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
        return services.BuildServiceProvider();
    }
}
