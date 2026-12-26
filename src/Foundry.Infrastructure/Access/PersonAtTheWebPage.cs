using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Infrastructure.Access;

/// <summary>The port <see cref="IPersonAtTheWebPage"/>: the person Access reads from the identity of the request, as long as their address is verified. It decides nothing else.</summary>
internal sealed class PersonAtTheWebPage(IPersonSignedIn signedIn) : IPersonAtTheWebPage
{
    public string? Name() => signedIn.Read()?.Person.Standing is { } person && person.Holders.OfType<PersonEmail>().Any() ? person.Login : null;
}
