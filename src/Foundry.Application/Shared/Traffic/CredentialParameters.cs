using Foundry.Domain.Traffic;

namespace Foundry.Application.Shared.Traffic;

/// <summary>
/// Published language of Traffic observation (§11 Données, E2.17): the names of the query parameters that always carry a
/// credential, lower case, as Traffic observation reads them; no other context decides it again.
/// </summary>
public static class CredentialParameters
{
    public static IReadOnlySet<string> Names() => CredentialQuery.Standard().Names;
}
