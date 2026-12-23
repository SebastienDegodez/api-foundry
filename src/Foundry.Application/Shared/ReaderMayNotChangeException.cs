namespace Foundry.Application.Shared;

/// <summary>
/// Refusal of a change asked by a person who only reads the team space: the right « API: Modify » is missing (A2.2), raised by
/// <see cref="IUserAuthorization"/>.
/// </summary>
public sealed class ReaderMayNotChangeException(string teamSpace) : Exception(Reason)
{
    public const string Reason = "ReaderMayNotChange";

    public string TeamSpace { get; } = teamSpace;
}
