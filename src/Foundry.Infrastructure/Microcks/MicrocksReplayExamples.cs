using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Reads, through Microcks' REST API and with reads only, the examples Microcks imported for a version of an API, each with
/// its request (parameters, headers, body) and its response (status, media type, headers, body), for the replay of the next
/// version (FR-302): the Anti-Corruption Layer of <see cref="MicrocksServiceMessages"/>. None without a Microcks to read; a
/// Microcks that does not answer is the catalogue's <see cref="CatalogueMicrocksUnavailableException"/>.
/// </summary>
internal sealed class MicrocksReplayExamples(MicrocksReads? reads) : IReplayExamplesGateway
{
    public async ValueTask<IReadOnlyList<ReplayableExample>> ExamplesOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        if (reads is null)
        {
            return [];
        }

        try
        {
            return [.. (await MicrocksServiceMessages.OfAsync(reads, api, cancellationToken).ConfigureAwait(false)).Select(Example)];
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new CatalogueMicrocksUnavailableException(unavailable);
        }
    }

    private static ReplayableExample Example(MicrocksMessagePair pair) => new(
        pair.Operation,
        pair.Name,
        new ReplayedRequest([.. MicrocksServiceMessages.Parameters(pair.Request)], [.. MicrocksServiceMessages.Headers(pair.Request)], pair.Request.Path("content").AsText(string.Empty)),
        new ReplayedResponse(
            pair.Response.Path("status").AsText(string.Empty), pair.Response.Path("mediaType").AsText(string.Empty),
            [.. MicrocksServiceMessages.Headers(pair.Response)], pair.Response.Path("content").AsText(string.Empty)));
}
