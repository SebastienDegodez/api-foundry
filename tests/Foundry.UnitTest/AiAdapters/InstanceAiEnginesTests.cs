using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Ai;

namespace Foundry.UnitTest.AiAdapters;

/// <summary>The engines of the instance behind the one gateway (E4.5): all their enabled engines, each question to the engine of its provider only. Real engines, real scripted executable.</summary>
[Collection(AiTimingGroup.Name)]
public sealed class InstanceAiEnginesTests : IDisposable
{
    private static readonly AiProvider Copilot = new("copilot-cli");
    private static readonly AiProvider OpenAi = new("openai");
    private static readonly AskedField Price = new("POST /pastry", "request.body.price", "price", "{\"type\":\"number\"}");

    private readonly CopilotScripts scripts = new();

    public void Dispose() => scripts.Dispose();

    [Fact]
    public async Task ListsTheEnginesOfEveryAdapterAndAsksOnlyTheOneOfTheProvider()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "The scripts of Copilot CLI are shell scripts");
        using var engines = new InstanceAiEngines(
        [
            new CopilotCliEngine(scripts.Path("answers"), "gpt-4.1", TimeSpan.FromSeconds(60)),
            new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("http://localhost:1/v1"), "gpt-4o-mini", null, TimeSpan.FromSeconds(5), 1), EnabledSpaces.Every(), _ => { }),
        ]);

        Assert.Equal([Copilot, OpenAi], engines.Enabled().Select(enabled => enabled.Provider));
        Assert.Equal("gpt-4.1", (await engines.FillAsync(new AiQuestion(Copilot, [Price]), TestContext.Current.CancellationToken))?.Model);
        Assert.Null(await engines.FillAsync(new AiQuestion(OpenAi, [Price]), TestContext.Current.CancellationToken));
        Assert.Null(await engines.FillAsync(new AiQuestion(new AiProvider("local"), [Price]), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AsksAsynchronouslyOnlyTheEngineOfTheProvider()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "The scripts of Copilot CLI are shell scripts");
        using var engines = new InstanceAiEngines(
        [
            new CopilotCliEngine(scripts.Path("answers"), "gpt-4.1", TimeSpan.FromSeconds(60)),
            new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("http://localhost:1/v1"), "gpt-4o-mini", null, TimeSpan.FromSeconds(5), 1), EnabledSpaces.Every(), _ => { }),
        ]);

        Assert.Equal("gpt-4.1", (await engines.FillAsync(new AiQuestion(Copilot, [Price]), TestContext.Current.CancellationToken))?.Model);
        Assert.Null(await engines.FillAsync(new AiQuestion(OpenAi, [Price]), TestContext.Current.CancellationToken));
        Assert.Null(await engines.FillAsync(new AiQuestion(new AiProvider("local"), [Price]), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task WithoutEngineNothingIsAnsweredAsynchronously()
    {
        using var none = new InstanceAiEngines([]);

        Assert.Null(await none.FillAsync(new AiQuestion(Copilot, [Price]), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AnEngineNotEnabledIsAskedNothing()
    {
        using var engines = new InstanceAiEngines([new CopilotCliEngine(null, null, TimeSpan.FromSeconds(1))]);

        Assert.Empty(engines.Enabled());
        Assert.Null(await engines.FillAsync(new AiQuestion(Copilot, [Price]), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task WithoutEngineThereIsNothingEnabledAndNothingAnswered()
    {
        using var none = new InstanceAiEngines([]);

        Assert.Empty(none.Enabled());
        Assert.Null(await none.FillAsync(new AiQuestion(Copilot, [Price]), TestContext.Current.CancellationToken));
    }
}
