using Foundry.IntegrationTest.Containers;
using Foundry.IntegrationTest.Forges;

namespace Foundry.IntegrationTest.Ai;

/// <summary>
/// An OpenAI-compatible endpoint simulated by the shared Microcks of the run (PRD §11 Tests): the contract
/// <c>openai/openai-ai-engine.yaml</c> is imported once and Foundry's engine is pointed at its mock. No hand-made server,
/// no provider: every answer is Microcks', and the request's model picks it (its JSON_BODY dispatcher). Three other
/// contracts: one that answers three seconds late, one that answers only the request whose Authorization header carries
/// the key <see cref="Key"/> (SCRIPT dispatcher), 401 otherwise, and one whose answer depends on the skills the prompt
/// holds. Port of the Java <c>OpenAiSimulation</c> and <c>SkillsSimulation</c> endpoints.
/// </summary>
internal static class OpenAiSimulation
{
    internal const string Version = "1.0.0";

    /// <summary>The only key the keyed service accepts, as « Bearer simulated-key ».</summary>
    internal const string Key = "simulated-key";

    internal const string Model = "gpt-4o-mini";

    private static readonly ForgeSimulation Plain = Simulation("OpenAI-compatible AI engine", "openai-ai-engine.yaml");
    private static readonly ForgeSimulation Slow = Simulation("OpenAI-compatible AI engine slow", "openai-ai-engine-slow.yaml");
    private static readonly ForgeSimulation Keyed = Simulation("OpenAI-compatible AI engine keyed", "openai-ai-engine-keyed.yaml");
    private static readonly ForgeSimulation Skills = Simulation("OpenAI-compatible AI engine skills", "openai-ai-engine-skills.yaml");

    /// <summary>The endpoint whose model picks the answer.</summary>
    internal static Uri PlainUrl(SharedInfrastructure infrastructure) => Plain.Url(infrastructure);

    /// <summary>The endpoint that answers three seconds late.</summary>
    internal static Uri SlowUrl(SharedInfrastructure infrastructure) => Slow.Url(infrastructure);

    /// <summary>The endpoint that answers only the key <see cref="Key"/>.</summary>
    internal static Uri KeyedUrl(SharedInfrastructure infrastructure) => Keyed.Url(infrastructure);

    /// <summary>The endpoint whose answer depends on the skills of the prompt.</summary>
    internal static Uri SkillsUrl(SharedInfrastructure infrastructure) => Skills.Url(infrastructure);

    private static ForgeSimulation Simulation(string service, string file) => new(service, Version, "openai/" + file);
}
