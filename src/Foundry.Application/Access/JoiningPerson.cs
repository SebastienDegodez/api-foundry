using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Who asks to join a team space: the person signed in to the web page, by their verified address. Takes its port as an argument.</summary>
internal static class JoiningPerson
{
    /// <summary>What their identity says of them; refused with <see cref="WebSignInRequiredException"/> to a token, an agent or a partner.</summary>
    internal static PersonStanding Of(IPersonSignedIn signedIn) => (signedIn.Read() ?? throw new WebSignInRequiredException()).Person.Standing;

    /// <summary>Their address; none when their provider does not say that it verified it.</summary>
    internal static PersonEmail? VerifiedAddress(this PersonStanding person) => person.Holders.OfType<PersonEmail>().FirstOrDefault();

    /// <summary>Their address; refused with <see cref="AddressNotVerifiedException"/> when their provider does not say that it verified it.</summary>
    internal static PersonEmail RequireAddress(this PersonStanding person) => person.VerifiedAddress() ?? throw new AddressNotVerifiedException();
}
