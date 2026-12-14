using Foundry.Domain.Traffic;

namespace Foundry.Application.Design;

/// <summary>
/// The names of the query parameters that always carry a credential (§11 Données, E2.17), lower case, as the domain's
/// <c>CredentialQuery.Standard()</c> defines them: the contract coverage and the consolidated contract never list them.
/// </summary>
public static class CredentialParameters
{
    public static IReadOnlySet<string> Names() => CredentialQuery.Standard().Names;
}
