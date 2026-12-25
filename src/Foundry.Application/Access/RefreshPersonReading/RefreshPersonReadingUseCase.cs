using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="RefreshPersonReadingCommand"/> (A6.1): what the identity provider just said of the person who signed in takes the place
/// of what it said before, so that a group taken away is taken away from their personal tokens too. Each person refreshes their own
/// reading alone, and nothing is kept of a person who created no token.
/// </summary>
public sealed class RefreshPersonReadingUseCase(IPersonReadingsGateway readings, IPersonSignedIn signedIn, IUserAuthorization authorization)
{
    public async Task HandleAsync(RefreshPersonReadingCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        authorization.RequireInternalUser();
        if (signedIn.Read() is { } reading && reading.Person.Id == command.Person)
        {
            await readings.RefreshAsync(reading, cancellationToken);
        }
    }
}
