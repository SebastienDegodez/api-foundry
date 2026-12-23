namespace Foundry.Domain.Access;

/// <summary>Whom a role is given to in a team space (A2.2, A2.3): a group of the identity provider (<see cref="GroupName"/>) or one person (<see cref="PersonEmail"/>).</summary>
public abstract record RoleHolder
{
    private protected RoleHolder(string value)
    {
        Value = value;
    }

    public string Value { get; }
}
