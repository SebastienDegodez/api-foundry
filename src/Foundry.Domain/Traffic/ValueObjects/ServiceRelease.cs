namespace Foundry.Domain.Traffic;

/// <summary>
/// The service of a resource and its version (<c>service.name</c>, <c>service.version</c>, E2.4), either unknown.
/// </summary>
public sealed record ServiceRelease(ServiceName? Name, ServiceVersion? Version)
{
    /// <summary>The release these observed texts name: a blank or too long name, or version, reads as unknown (§11 Données).</summary>
    internal static ServiceRelease Observed(string? name, string? version) =>
        new(name is null ? null : ServiceName.Read(name), version is null ? null : ServiceVersion.Read(version));
}
