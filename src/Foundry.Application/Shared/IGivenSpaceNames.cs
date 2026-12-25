namespace Foundry.Application.Shared;

/// <summary>
/// The names the administrators of the instance gave to the team spaces (A2.2), so that no text written for people outside the
/// company holds one (FR-607). In <c>Shared</c>, as <see cref="IUserAuthorization"/>, and served by Access: the Catalogue asks for
/// them and Access already reads the Catalogue, so a query published by Access would close a loop between the two.
/// </summary>
public interface IGivenSpaceNames
{
    /// <summary>
    /// The identifier of every space created or named by a decision and every name it was ever given, present or past; none when
    /// the journal of the spaces cannot be read whole, which is not the same as no name.
    /// </summary>
    Task<IReadOnlyList<string>?> EverGivenAsync(CancellationToken cancellationToken);
}
