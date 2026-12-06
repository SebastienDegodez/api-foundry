using Foundry.Api.Proposals;
using Foundry.Api.Security;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Design;

/// <summary>
/// The AI engines (E4.5): those the instance enables for the caller's team space and the one it chose
/// (<c>GET /api/ai-engines</c>, zone 6 of the Context screen, read only: the team chooses in <c>.foundry/config.yaml</c>), and
/// the Administration screen of the AI providers, for an administrator only (<c>NotAnAdministrator</c>, 403): the providers
/// the instance enables and the team spaces each serves (<c>GET /api/admin/ai-providers</c>), and the AI calls of the last
/// thirty days (<c>GET /api/admin/ai-usage</c>, §11 Audit). Translates the request into the use cases' inputs.
/// </summary>
internal static class AiEndpoints
{
    /// <summary>The period of the AI usage, Java's <c>USAGE_PERIOD</c>.</summary>
    internal static readonly TimeSpan UsagePeriod = TimeSpan.FromDays(30);

    public static RouteGroupBuilder MapAiEngines(this RouteGroupBuilder api)
    {
        api.MapGet("/ai-engines", (HttpContext context, CallerTeamSpace caller, ListAiEnginesUseCase list) =>
        {
            var engines = list.List(caller.Of(context));
            return new AiEnginesView([.. engines.Engines.Select(engine => new EngineView(engine.Provider.Identifier, engine.Model))], engines.Chosen?.Identifier);
        });
        api.MapGet("/admin/ai-providers", (HttpContext context, FoundryAdministrators administrators, ListAiProvidersUseCase list) =>
        {
            administrators.Check(context.User);
            return new AiProvidersView([.. list.List().Engines.Select(AiProviderView.Of)]);
        });
        api.MapGet("/admin/ai-usage", (HttpContext context, FoundryAdministrators administrators, ListAiUsageUseCase list, TimeProvider clock) =>
        {
            administrators.Check(context.User);
            var usage = list.List(new ListAiUsageQuery(clock.GetUtcNow() - UsagePeriod));
            return new AiUsageView(
                (long)UsagePeriod.TotalDays,
                [.. usage.Providers.Select(provider => new AiProviderCallsView(provider.Provider.Identifier, provider.Calls))],
                [.. usage.Latest.Select(AiCallView.Of)],
                [.. usage.Unreadable.Select(space => space.Value)],
                usage.Listed);
        });
        return api;
    }
}

/// <summary>The engines the instance enables for the team space, and the provider it uses (Java <c>AiEnginesView</c>).</summary>
internal sealed record AiEnginesView(IReadOnlyList<EngineView> Engines, string? Chosen);

/// <summary>An enabled engine: its provider and its model.</summary>
internal sealed record EngineView(string Provider, string Model);

/// <summary>The providers the instance enables (Java <c>ProvidersView</c>).</summary>
internal sealed record AiProvidersView(IReadOnlyList<AiProviderView> Providers);

/// <summary>
/// An enabled provider: its model, endpoint, where its secret comes from (never the secret), and the team spaces it serves:
/// every one, or those named (Java <c>ProviderView</c>).
/// </summary>
internal sealed record AiProviderView(string Provider, string Model, string Endpoint, string Credential, bool EverySpace, IReadOnlyList<string> Spaces)
{
    public static AiProviderView Of(EnabledEngine engine) => new(engine.Provider.Identifier, engine.Model, engine.Connection.Endpoint,
        engine.Connection.Credential, engine.Spaces.IsEvery(), [.. engine.Spaces.Named.Select(space => space.Value)]);
}

/// <summary>
/// The AI calls of the period: per provider, then the latest; the team spaces whose journal could not be read, left out of
/// both; and whether the journals could be listed at all (Java <c>UsageView</c>).
/// </summary>
internal sealed record AiUsageView(long Days, IReadOnlyList<AiProviderCallsView> Providers, IReadOnlyList<AiCallView> Latest, IReadOnlyList<string> Unreadable, bool Listed);

/// <summary>How many calls a provider received over the period.</summary>
internal sealed record AiProviderCallsView(string Provider, long Calls);

/// <summary>One AI call: its team space, time (<c>Instant.toString</c>), provider, model, skill, input and score.</summary>
internal sealed record AiCallView(string TeamSpace, string At, string Provider, string Model, string Skill, string Input, string Score)
{
    public static AiCallView Of(AiCallEntry entry) => new(entry.TeamSpaceId.Value, DecisionHistoryView.InstantText(entry.At), entry.Call.Provider.Identifier,
        entry.Call.Model, entry.Call.Skill, entry.Call.Input, entry.Call.Score.Text());
}
