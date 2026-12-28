using Foundry.Application.ContractScores;
using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;

namespace Foundry.UnitTest.ContractScores;

/// <summary>The status of each level, by its code and by its words: those of the agents are the same in every language.</summary>
public class StatusWordingTest
{
    [Theory]
    [InlineData(ReadinessLevel.NotReady, "human-only", "Human-only")]
    [InlineData(ReadinessLevel.Basic, "machine-readable", "Machine-readable")]
    [InlineData(ReadinessLevel.Ready, "agent-ready", "Agent-ready")]
    [InlineData(ReadinessLevel.Best, "agent-native", "Agent-native")]
    public void The_agents_have_the_same_words_in_every_language(ReadinessLevel level, string code, string words)
    {
        Assert.Equal(code, StatusNames.OfAgents(level));
        Assert.Equal((words, words), Words(code));
    }

    [Theory]
    [InlineData(ReadinessLevel.NotReady, "not-ready", "Not ready", "Pas prête")]
    [InlineData(ReadinessLevel.Basic, "basic", "Basic", "Base")]
    [InlineData(ReadinessLevel.AlmostReady, "almost-ready", "Almost ready", "Presque prête")]
    [InlineData(ReadinessLevel.Ready, "ready", "Ready", "Prête")]
    [InlineData(ReadinessLevel.Best, "exemplary", "Exemplary", "Exemplaire")]
    public void The_humans_have_the_words_of_their_language(ReadinessLevel level, string code, string english, string french)
    {
        Assert.Equal(code, StatusNames.OfHumans(level));
        Assert.Equal((english, french), Words(code));
    }

    private static (string English, string French) Words(string code) =>
        (MessageBundle.For(Language.English).Text("ui.score.status." + code), MessageBundle.For(Language.French).Text("ui.score.status." + code));
}
