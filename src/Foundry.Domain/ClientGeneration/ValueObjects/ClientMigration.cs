using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The migration of a client from the version its lock fixes to another one (FR-505). A client already generated at that
/// version has none (<see cref="ClientAlreadyAtVersionException"/>).
/// </summary>
public sealed record ClientMigration
{
    public ClientMigration(ApiIdentity from, ApiVersion to)
    {
        ArgumentNullException.ThrowIfNull(from);
        From = from.Version == to ? throw new ClientAlreadyAtVersionException(from) : from;
        To = to;
    }

    /// <summary>The API at the version the client was generated from.</summary>
    public ApiIdentity From { get; }

    public ApiVersion To { get; }

    /// <summary>The API at the version aimed at.</summary>
    public ApiIdentity Target => From with { Version = To };
}
