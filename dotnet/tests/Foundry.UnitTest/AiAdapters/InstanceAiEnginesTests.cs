using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Ai;

namespace Foundry.UnitTest.AiAdapters;

/// <summary>The engines of the instance behind the one gateway (E4.5): all their enabled engines, each question to the engine of its provider only. Real engines, real scripted executable.</summary>
public sealed class InstanceAiEnginesTests : IDisposable
{
    private static readonly AiProvider Copilot = new("copilot-cli");
    private static readonly AiProvider OpenAi = new("openai");
    private static readonly AskedField Price = new("POST /pastry", "request.body.price", "price", "{\"type\":\"number\"}");

    private readonly CopilotScripts scripts = new();

    public void Dispose() => scripts.Dispose();

    [Fact]
    public void ListsTheEnginesOfEveryAdapterAndAsksOnlyTheOneOfTheProvider()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "The scripts of Copilot CLI are shell scripts");
        using var copilot = new CopilotCliEngine(scripts.Path("answers"), "gpt-4.1", TimeSpan.FromSeconds(10));
        using var openAi = new OpenAiCompatibleEngine(new Uri("http://localhost:1/v1"), "gpt-4o-mini", null, EnabledSpaces.Every(), TimeSpan.FromSeconds(1), 1, _ => { });
        var engines = new InstanceAiEngines([copilot, openAi]);

        Assert.Equal([Copilot, OpenAi], engines.Enabled().Select(enabled => enabled.Provider));
        Assert.Equal("gpt-4.1", engines.Fill(new AiQuestion(Copilot, [Price]))?.Model);
        Assert.Null(engines.Fill(new AiQuestion(OpenAi, [Price])));
        Assert.Null(engines.Fill(new AiQuestion(new AiProvider("local"), [Price])));
    }

    [Fact]
    public void AnEngineNotEnabledIsAskedNothing()
    {
        using var disabled = new CopilotCliEngine(null, null, TimeSpan.FromSeconds(1));
        var engines = new InstanceAiEngines([disabled]);

        Assert.Empty(engines.Enabled());
        Assert.Null(engines.Fill(new AiQuestion(Copilot, [Price])));
    }

    [Fact]
    public void WithoutEngineThereIsNothingEnabledAndNothingAnswered()
    {
        var none = new InstanceAiEngines([]);

        Assert.Empty(none.Enabled());
        Assert.Null(none.Fill(new AiQuestion(Copilot, [Price])));
    }
}
