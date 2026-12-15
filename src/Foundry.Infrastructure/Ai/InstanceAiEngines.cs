using Foundry.Application.Design;

namespace Foundry.Infrastructure.Ai;

/// <summary>
/// The AI engines of the instance behind the one gateway (E4.5): their enabled engines together, and each question to the
/// first engine that enables the question's provider.
/// </summary>
internal sealed class InstanceAiEngines : IAiEngineGateway, IDisposable
{
    private readonly IReadOnlyList<IAiEngineGateway> engines;

    public InstanceAiEngines(IEnumerable<IAiEngineGateway> engines)
    {
        this.engines = [.. engines];
    }

    /// <summary>Disposes the engines that are disposable (the connections and the caps they hold).</summary>
    public void Dispose()
    {
        foreach (var engine in engines.OfType<IDisposable>())
        {
            engine.Dispose();
        }
    }

    /// <summary>The start checks of the engines that have one (the key file of an OpenAI-compatible endpoint), one after the other.</summary>
    public async Task CheckStartAsync(CancellationToken cancellationToken)
    {
        foreach (var engine in engines.OfType<OpenAiCompatibleEngine>())
        {
            await engine.CheckKeyAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public IReadOnlyList<EnabledEngine> Enabled() => [.. engines.SelectMany(engine => engine.Enabled())];

    public ValueTask<AiAnswer?> FillAsync(AiQuestion question, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(question);
        return EngineOf(question) is { } engine ? engine.FillAsync(question, cancellationToken) : ValueTask.FromResult<AiAnswer?>(null);
    }

    private IAiEngineGateway? EngineOf(AiQuestion question) =>
        engines.FirstOrDefault(engine => engine.Enabled().Any(enabled => enabled.Provider.Equals(question.Provider)));
}
