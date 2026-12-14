using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.AiGapFilling;

/// <summary>
/// The AI engine of the acceptance tests, simulated at the port (no provider is ever run): the instance enables one
/// provider with its model; asked about a gap, it proposes the value the scenario scripts for the field of that name, and
/// records every question so that a scenario can tell no call was made. The provider adapters are proven apart.
/// </summary>
internal sealed class SimulatedAiEngine : IAiEngineGateway
{
    private readonly List<EnabledEngine> engines = [];
    private readonly Dictionary<string, string> proposals = [];
    private readonly Dictionary<string, string> citations = [];
    private readonly List<AiQuestion> asked = [];
    private readonly List<AiProvider> silent = [];
    private string? answering;

    /// <summary>The instance enables this provider and model for every team space.</summary>
    public void Enable(AiProvider provider, string model) => Enable(provider, model, EnabledSpaces.Every());

    /// <summary>The instance enables this provider and model for these team spaces.</summary>
    public void Enable(AiProvider provider, string model, EnabledSpaces spaces) =>
        engines.Add(new EnabledEngine(provider, model, spaces, new EngineConnection(provider.Identifier, "")));

    /// <summary>Asked about a field of this name, the engine proposes this JSON value.</summary>
    public void Proposes(string field, string json) => proposals[field] = json;

    /// <summary>
    /// Asked about a field of this name, the engine proposes this JSON value and says it applied the skill of this name
    /// (E4.1).
    /// </summary>
    public void Proposes(string field, string json, string skill)
    {
        proposals[field] = json;
        citations[field] = skill;
    }

    /// <summary>The engine of this provider answers nothing, as a failure or a timeout.</summary>
    public void Silences(AiProvider provider) => silent.Add(provider);

    /// <summary>The engine answers with this model, not the one the instance enabled, as a provider routing to another.</summary>
    public void AnswersWith(string model) => answering = model;

    /// <summary>Every question the engine was asked, in order.</summary>
    public IReadOnlyList<AiQuestion> Questions() => [.. asked];

    public IReadOnlyList<EnabledEngine> Enabled() => [.. engines];

    public ValueTask<AiAnswer?> FillAsync(AiQuestion question, CancellationToken cancellationToken) => ValueTask.FromResult(Fill(question));

    private AiAnswer? Fill(AiQuestion question)
    {
        asked.Add(question);
        var engine = engines.FirstOrDefault(candidate => candidate.Provider.Equals(question.Provider) && !silent.Contains(candidate.Provider));
        return engine is null
            ? null
            : new AiAnswer(
                answering ?? engine.Model,
                [.. question.Fields.Select(field => new AiReply(proposals.GetValueOrDefault(field.Name), citations.GetValueOrDefault(field.Name)))]);
    }
}
