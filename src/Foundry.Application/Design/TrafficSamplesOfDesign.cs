using Foundry.Application.Design.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The implementation of <see cref="IDesignTrafficSamples"/> (FR-302, E2.15, E2.16, NFR-02): the exchanges the team
/// space received since the moment asked, read through <c>ListObservedExchanges</c>, grouped in the equivalence classes
/// of the operations of the API (<c>traffic.dedup v1</c>, as for the traffic candidates); each body value the sender
/// masked takes the value the resolution of PRD §9 gives it, the team space's generation settings read only then.
/// <list type="bullet">
/// <item>A sample that still holds a masked value (no seed, no rank resolves it, a masked parameter or an undeclared
/// field) is left out: no mark of masking leaves Test design.</item>
/// <item>A sample whose call showed in clear a value shaped as personal data or a secret, or given to a credential
/// field (<see cref="ObservedCase.ShowsValueInClear"/>), is left out: the sender did not mask it, Foundry does not write
/// it.</item>
/// <item>No request header is given but <see cref="WrittenHeaders"/>: never <c>Authorization</c> nor
/// <c>Cookie</c>.</item>
/// </list>
/// No entry point: the catalogue's adapter calls it through the interface.
/// </summary>
public sealed class TrafficSamplesOfDesign(ITrafficDesignSources sources, IObservedExchanges exchanges, IGenerationSettings settings, IDrawSource draws)
    : IDesignTrafficSamples
{
    /// <summary>The only request headers a sample may give, in any case.</summary>
    private static readonly string[] WrittenHeaders = ["Content-Type", "Accept"];

    public async ValueTask<IReadOnlyList<PublishedTrafficSample>> SampledSinceAsync(TeamSpaceId teamSpaceId, ApiIdentity api, DateTimeOffset since, CancellationToken cancellationToken)
    {
        var received = await exchanges.ReceivedAfterAsync(teamSpaceId, since, cancellationToken);
        var observed = await TrafficReads.Of(sources).ObservedAsync(teamSpaceId, [.. received.Select(exchange => exchange.Exchange)], cancellationToken);
        if (TrafficCandidates.Of(observed).Apis.FirstOrDefault(found => found.Api.Equals(api)) is not { } candidates)
        {
            return [];
        }

        var cases = candidates.Cases;
        // Stryker disable once Conditional : equivalent, without a masked value the resolution is never read, only the settings are read for nothing
        var resolution = cases.HoldsMaskedValue() ? await MaskedValueResolutions.OfAsync(settings, draws, teamSpaceId, cancellationToken) : null;
        // Unmasked keeps the classes in their order: each one is read beside the class as it was received.
        return [.. cases.Unmasked(resolution).Stream().Zip(cases.Stream())
            .Where(found => !found.Second.ShowsValueInClear())
            .Select(found => (Candidate: found.First.Candidate(), Calls: found.First.Calls().Value))
            .Where(found => !ShowsMaskedValue(found.Candidate))
            .Select(found => Published(found.Candidate, found.Calls))];
    }

    /// <summary>Whether a value of the sample is still the one its sender masked.</summary>
    private static bool ShowsMaskedValue(Example sample)
    {
        var request = sample.Request();
        var masked = sample.Values().KeepsMaskedValue()
            || request.Body?.HoldsMaskedValue() == true
            || sample.Response().Payload?.Body?.HoldsMaskedValue() == true;
        request.Parameters.ForEach((_, value) => masked |= value.HoldsMaskedValue());
        request.Parameters.ForEachHeader((_, value) => masked |= new ExampleValue(Quoted(value)).HoldsMaskedValue());
        return masked;
    }

    private static PublishedTrafficSample Published(Example sample, long calls)
    {
        var request = sample.Request();
        var parameters = new List<KeyValuePair<string, string>>();
        request.Parameters.ForEach((name, value) => parameters.Add(KeyValuePair.Create(name, value.Plain())));
        var headers = new List<KeyValuePair<string, string>>();
        request.Parameters.ForEachHeader((name, value) =>
        {
            if (WrittenHeaders.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                headers.Add(KeyValuePair.Create(name, value));
            }
        });
        var response = sample.Response();
        return new PublishedTrafficSample(
            sample.Operation().Value,
            sample.Name(),
            calls,
            (sample.Algorithm() ?? Technique.Traffic.Algorithm()!).Text(),
            new PublishedSampleRequest(parameters, headers, request.Body?.Json ?? string.Empty),
            new PublishedSampleResponse(response.Status, response.Payload?.MediaType.Value ?? string.Empty, response.Payload?.Body?.Json ?? string.Empty));
    }

    private static string Quoted(string text) => "\"" + text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";
}
