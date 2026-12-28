using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>Who decides which forges Foundry trusts, and reads them (EP-007). Takes its ports as arguments.</summary>
internal static class ForgeAdministrator
{
    /// <summary>
    /// The name of the administrator of the instance who signed in to the web page. Anyone else is refused before anything is read:
    /// <see cref="NotAnAdministratorException"/>, or <see cref="WebSignInRequiredException"/> for an administrator who is not on that page. An agent administers nothing.
    /// </summary>
    internal static string Of(IUserAuthorization authorization, IPersonSignedIn signedIn)
    {
        authorization.RequireAdministrator();
        return (signedIn.Read() ?? throw new WebSignInRequiredException()).Person.Standing.Login;
    }
}
