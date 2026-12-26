namespace Foundry.Domain.Access;

/// <summary>
/// What the instance allows its personal tokens (A6.2): whether they are open, and within which bounds. The longest duration counts when a token
/// is created, the rest at each call too, so that a decision reaches the tokens already created.
/// </summary>
public sealed record TokenPolicy(bool IsOpen, TokenBounds Bounds)
{
    /// <summary>What holds until an administrator decides: open, within the widest bounds.</summary>
    public static readonly TokenPolicy Undecided = new(true, TokenBounds.Widest);

    /// <summary>What a token created now is limited to.</summary>
    /// <exception cref="PersonalTokensClosedException">The personal tokens are closed.</exception>
    /// <exception cref="TokenPermissionNotAllowedException">The permission is no longer allowed.</exception>
    /// <exception cref="TokenDurationRefusedException">The duration is longer than the longest one allowed.</exception>
    public TokenTerms Grant(TokenScope scope, TokenDuration duration, DateTimeOffset now)
    {
        RequireOpen();
        Bounds.Require(scope.Permission, duration);
        return new TokenTerms(scope, TokenValidity.From(now, duration));
    }

    /// <summary>What a token already created still gives of its scope.</summary>
    internal TokenScope Limited(TokenScope scope) => scope.AtMost(Bounds.Strongest);

    /// <summary>Refuses every token, with <see cref="PersonalTokensClosedException"/>, while they are closed.</summary>
    internal void RequireOpen()
    {
        if (!IsOpen)
        {
            throw new PersonalTokensClosedException();
        }
    }
}
