using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What identifies a flow (E2.4): its service, by the key of its name, and its traits, the host and the version. Carried
/// by an observed call, or declared for an API: a declaration matches a call that carries everything it declares, so that
/// it is one of the <see cref="Declarable"/> identities of that call.
/// </summary>
public sealed record FlowIdentity(FlowName? Service, FlowTraits Traits)
{
    /// <summary>The identity these texts give, each blank text read as none.</summary>
    public static FlowIdentity Of(string? service, string? host, string? version) =>
        new(
            string.IsNullOrWhiteSpace(service) ? null : new FlowName(new FlowName(service).Key),
            new FlowTraits(
                string.IsNullOrWhiteSpace(host) ? null : new FlowHost(host),
                string.IsNullOrWhiteSpace(version) ? null : new FlowVersion(version)));

    /// <summary>The flow of a service, whatever its host and its version.</summary>
    public static FlowIdentity Named(FlowName service) => Of(service.Value, null, null);

    /// <summary>Whether it asks for a host or a version, not for a service alone.</summary>
    public bool Narrows() => Traits != FlowTraits.None;

    /// <summary>
    /// The identity an API declares: a version alone, which many services may share, is that of the service named as the
    /// API.
    /// </summary>
    public FlowIdentity DeclaredBy(ApiIdentity api) =>
        Service is null && Traits.Host is null ? Named(new FlowName(api.Name.Value)) with { Traits = Traits } : this;

    /// <summary>Every identity a declaration may hold that this call matches, at most eight: itself, then with parts left out.</summary>
    internal IEnumerable<FlowIdentity> Declarable() =>
        new[] { Service, null }.Distinct().SelectMany(service => Traits.Subsets().Select(traits => new FlowIdentity(service, traits)));
}
