using Foundry.Application.Shared;

namespace Foundry.Application.Design;

/// <summary>
/// Lists the AI providers the instance enables, for the administrator only (E4.5): any other user is refused with
/// <see cref="NotAnAdministratorException"/>.
/// </summary>
public sealed class ListAiProvidersUseCase(IAiEngineGateway engine, IUserAuthorization authorization)
{
    public AiProvidersViewModel List()
    {
        authorization.RequireAdministrator();
        return new([.. engine.Enabled()]);
    }
}
