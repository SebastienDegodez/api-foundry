using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Application.Traffic;

/// <summary>
/// Receives one OTLP trace export from a Collector (E2.1, E2.7), the team token of its <c>x-foundry-token</c> header
/// designating the team space: refused with <see cref="TrafficTokenRefusedException"/> before the export is read (E2.7);
/// a team space that switched its reception off refuses it unparsed with
/// <see cref="TrafficReceptionSwitchedOffException"/> (E2.5); the spans read in the export's encoding (E2.1) enter the
/// bounded queue between reception and keeping, or the export is refused with <see cref="TrafficQueueFullException"/>
/// and nothing of it is kept (§11 Scalabilité). Answers the export queued, which <see cref="KeepQueuedTracesUseCase"/>
/// keeps later.
/// </summary>
public sealed class IngestTracesUseCase(ITrafficTokensGateway tokens, ITeamTrafficSettingsGateway settings, ITraceReaderGateway reader, ITrafficQueue queue)
{
    /// <summary>
    /// Receives the export whose payload, in its encoding, these bytes hold: the receiver bounds them. The payload is
    /// read only once the token and the team space's reception are checked, so that a refused export is never inflated.
    /// </summary>
    public async ValueTask<QueuedTraces> IngestAsync(string? token, TraceEncoding encoding, Func<ReadOnlyMemory<byte>> payload, CancellationToken cancellationToken)
    {
        var teamSpace = await TeamSpaceOfAsync(token, cancellationToken);
        var reception = await settings.ReceptionOfAsync(teamSpace, cancellationToken);
        if (!reception.Receives())
        {
            throw new TrafficReceptionSwitchedOffException(teamSpace);
        }

        var spans = await reader.SpansAsync(encoding, payload(), cancellationToken);
        var traces = new QueuedTraces(teamSpace, new Spans(spans));
        if (!queue.Offer(traces))
        {
            throw new TrafficQueueFullException();
        }

        return traces;
    }

    private async ValueTask<TeamSpaceId> TeamSpaceOfAsync(string? token, CancellationToken cancellationToken) =>
        (Issued(token) is { } issued ? await tokens.TeamSpaceOfAsync(issued, cancellationToken) : null) ?? throw new TrafficTokenRefusedException();

    private static TrafficToken? Issued(string? token)
    {
        try
        {
            return new TrafficToken(token);
        }
        catch (TrafficTokenInvalidException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }
}
