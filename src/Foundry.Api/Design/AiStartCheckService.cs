using Foundry.Infrastructure.Ai;

namespace Foundry.Api.Design;

/// <summary>
/// Awaits the start check of the AI settings (E4.5) when the host starts: a key file that holds no key stops the start,
/// naming <c>foundry.ai.openai.key-path</c>, rather than the first call to the engine.
/// </summary>
internal sealed class AiStartCheckService(AiStartCheck check) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) => check.RunAsync(cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
