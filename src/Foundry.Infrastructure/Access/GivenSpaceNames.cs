using System.Data.Common;
using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The port <see cref="IGivenSpaceNames"/> (FR-607), read again on every call from the journal of the team spaces. A journal that
/// cannot be read, or that holds a line this version does not apply, leaves the names unknown and is told to the operator
/// (<see cref="UnreadSources"/>).
/// </summary>
internal sealed class GivenSpaceNames(IKeptSpacesGateway spaces, Action<string>? tell = null) : IGivenSpaceNames
{
    private const string Source = "the journal of the team spaces";

    private readonly UnreadSources unread = new(tell ?? StoreFiles.Warn);

    public async Task<IReadOnlyList<string>?> EverGivenAsync(CancellationToken cancellationToken)
    {
        try
        {
            return WholeOrTold(await spaces.ReadAsync(cancellationToken));
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException or InvalidDataException or DbException or ArchivedSpacesUnreadableException)
        {
            unread.Tell(Source, unreadable.Message);
            return null;
        }
    }

    private IReadOnlyList<string>? WholeOrTold(SpaceRegister register)
    {
        if (register.NamesEverGiven() is { } names)
        {
            unread.Forget(Source);
            return names;
        }

        unread.Tell(Source, "this version cannot apply a line about " + string.Join(", ", register.Unapplied.Select(entry => entry.Space?.Value ?? "a space nobody can tell").Distinct()));
        return null;
    }
}
