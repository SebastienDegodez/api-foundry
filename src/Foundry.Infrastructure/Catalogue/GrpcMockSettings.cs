using Foundry.Domain.Catalogue;
using Foundry.Toolkit.Settings;
using Microsoft.Extensions.Configuration;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The address people reach the gRPC mocks of Microcks at (<c>foundry.microcks.grpc-url</c>, FR-105): Microcks answers gRPC on a port of its own, and
/// its API does not tell it. Without it, none is made up from another address of Microcks: the page of a method says that it is missing.
/// </summary>
internal static class GrpcMockSettings
{
    internal const string Address = "foundry.microcks.grpc-url";

    /// <summary>
    /// The address given, none when there is none. One that is no http address, or https for TLS, of a host alone stops the start
    /// (<see cref="InvalidOperationException"/>): it would be written in a command no gRPC client runs.
    /// </summary>
    internal static GrpcMockAddress? AddressOf(IConfiguration configuration)
    {
        if (FoundrySettings.Text(configuration, Address)?.Trim() is not { Length: > 0 } written)
        {
            return null;
        }

        // The value is not repeated: it may hold a password.
        return GrpcMockAddress.Given(written) ?? throw new InvalidOperationException($"{Address} must be an http address, or an https one for TLS, of a host and its port alone");
    }
}
