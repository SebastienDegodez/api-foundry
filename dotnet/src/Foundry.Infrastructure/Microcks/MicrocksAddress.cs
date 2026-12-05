namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Where Microcks answers: its configured base URL, base path included (<c>https://tools.example/microcks</c>), followed
/// by the path of an API call. Never resolved against an absolute path, which would drop that base path.
/// </summary>
internal sealed class MicrocksAddress(Uri microcks)
{
    private readonly string baseAddress = microcks.OriginalString.TrimEnd('/');

    /// <summary>The address of this API path, <c>/api/...</c>, under the base URL.</summary>
    public Uri Of(string path) => new(baseAddress + path, UriKind.Absolute);
}
