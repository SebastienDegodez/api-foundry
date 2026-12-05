using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Traffic;

/// <summary>The calls a browser recorded in one HAR file, in their order, and the entries that were no HTTP call (E2.17).</summary>
public sealed record Recording(ValueList<RecordedCall> Calls, IgnoredEntries Ignored)
{
    /// <summary>
    /// The credential headers its calls carry unmasked, request or response, and the credential parameters of their
    /// queries (§11 Données).
    /// </summary>
    public ExposedCredentials ExposedCredentials() => ExposedCredentials(ServedHosts.Named([]));

    /// <summary>
    /// The credential headers its calls carry unmasked, request or response, and the parameters of their queries that
    /// carry a credential at the host they reached (§11 Données).
    /// </summary>
    public ExposedCredentials ExposedCredentials(ServedHosts hosts) =>
        new(Calls.SelectMany(call => call.ExposedCredentials()), Calls.SelectMany(call => call.ExposedQueryCredentials(hosts)));

    /// <summary>
    /// Its calls to the hosts served as exchanges, without their credential headers and query parameters; the others
    /// ignored and counted with the entries that were no call.
    /// </summary>
    public RecordingImport Within(ServedHosts hosts)
    {
        var kept = Calls.Where(call => call.Within(hosts)).Select(call => call.WithoutCredentials(hosts)).ToList();
        return new RecordingImport(new Exchanges(kept), Ignored.Plus(Calls.Count - (long)kept.Count));
    }
}
