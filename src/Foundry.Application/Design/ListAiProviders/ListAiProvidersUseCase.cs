namespace Foundry.Application.Design;

/// <summary>
/// Lists the AI providers the instance enables, for the administrator (E4.5).
/// </summary>
public sealed class ListAiProvidersUseCase(IAiEngineGateway engine)
{
    public AiProvidersViewModel List() => new([.. engine.Enabled()]);
}
