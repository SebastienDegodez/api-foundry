using Foundry.Application.Shared.Design;
using Foundry.Infrastructure.Microcks;

namespace Foundry.Cli;

/// <summary>
/// How the command line reads Microcks, as the server does: its address, checked first, and the read-only service
/// account (client id, secret file and, when Keycloak protects Microcks, its token endpoint), read only when Microcks is
/// the source. No address: Microcks is unavailable.
/// </summary>
internal sealed class MicrocksConnection
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly Uri? address;
    private readonly MicrocksOptions options;
    private readonly CliEnvironment environment;

    private MicrocksConnection(Uri? address, MicrocksOptions options, CliEnvironment environment)
    {
        this.address = address;
        this.options = options;
        this.environment = environment;
    }

    /// <summary>Checks the addresses of Microcks before anything is read.</summary>
    public static MicrocksConnection Of(CliEnvironment environment, MicrocksOptions options)
    {
        if (environment.Value(options.TokenUrl, "FOUNDRY_MICROCKS_TOKEN_URL") is { } tokenUrl)
        {
            Address("--microcks-token-url", tokenUrl);
        }
        return new MicrocksConnection(
            environment.Value(options.Url, "FOUNDRY_MICROCKS_URL") is { } url ? Address("--microcks-url", url) : null,
            options,
            environment);
    }

    public IMicrocksContractsGateway Contracts() =>
        address is null ? new NoMicrocks() : new MicrocksRestContracts(address, Timeout, Reader());

    private static Uri Address(string option, string value) =>
        HttpAddresses.Of(value) ?? throw new UsageRefusedException("usage.address", option, value);

    private MicrocksServiceAccount Reader() =>
        MicrocksServiceAccount.WithSecretFile(
            environment.Value(options.TokenUrl, "FOUNDRY_MICROCKS_TOKEN_URL") is { } tokenUrl ? new Uri(tokenUrl) : null,
            environment.Value(options.ClientId, "FOUNDRY_MICROCKS_CLIENT_ID") ?? "foundry-reader",
            environment.Value(options.ClientSecretFile, "FOUNDRY_MICROCKS_CLIENT_SECRET_PATH"));
}
