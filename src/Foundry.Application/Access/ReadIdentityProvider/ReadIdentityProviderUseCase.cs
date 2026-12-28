using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>
/// Reads the identity provider and what it sent of the person who asks (A1.7), so that they know which groups to give a role in a team space:
/// for an administrator of the instance alone, and of themselves alone.
/// </summary>
public sealed class ReadIdentityProviderUseCase(IReceivedIdentity received, IUserAuthorization authorization)
{
    public IdentityProviderViewModel Handle()
    {
        authorization.RequireAdministrator();
        return new(received.Provider(), received.Person());
    }
}
