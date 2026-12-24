namespace Foundry.Domain.Access;

/// <summary>
/// Where a right on an API comes from: the role held in the team space, none when they were only given the API, and the
/// decision on this API, kept only when it gives more than the role.
/// </summary>
public sealed record RightOrigin
{
    private RightOrigin(SpaceRole? role, ApiRightDecision? exception)
    {
        Role = role;
        Exception = exception;
    }

    public SpaceRole? Role { get; }

    public ApiRightDecision? Exception { get; }

    /// <summary>The origin of the right of someone with this role, this decision on the API, or both.</summary>
    internal static RightOrigin Of(SpaceRole? role, ApiRightDecision? given) =>
        role?.OnEveryApi() >= given?.Change.Right.To ? new RightOrigin(role, null) : new RightOrigin(role, given);

    internal ApiRight Strongest() => Exception?.Change.Right.To ?? Role!.Value.OnEveryApi();
}
