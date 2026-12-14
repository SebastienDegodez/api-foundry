namespace Foundry.Application.Design;

/// <summary>
/// The AI engine of an instance that enables none, such as the CLI: it never answers, so every generation is the one
/// without AI (E4.5).
/// </summary>
internal sealed class NoAiEngine : IAiEngineGateway
{
    public IReadOnlyList<EnabledEngine> Enabled() => [];

    public AiAnswer? Fill(AiQuestion question) => null;

    public ValueTask<AiAnswer?> FillAsync(AiQuestion question, CancellationToken cancellationToken) => ValueTask.FromResult<AiAnswer?>(null);
}
