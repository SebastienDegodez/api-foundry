using Foundry.Application.Catalogue;

namespace Foundry.Infrastructure.Microcks;

/// <summary>What the calls on a mock and on a recette share: the message a request is sent as, and the bounded reading of an answer.</summary>
internal static class TargetMessages
{
    /// <summary>The message of this request, with these of its headers, the body without a media type of its own.</summary>
    public static HttpRequestMessage Of(Uri address, MockRequest request, IEnumerable<KeyValuePair<string, string>> headers)
    {
        var message = new HttpRequestMessage(new HttpMethod(request.Method), address);
        if (request.Body.Length > 0)
        {
            message.Content = new StringContent(request.Body);
            message.Content.Headers.ContentType = null;
        }

        foreach (var (name, value) in headers)
        {
            if (!message.Headers.TryAddWithoutValidation(name, value))
            {
                message.Content?.Headers.TryAddWithoutValidation(name, value);
            }
        }

        return message;
    }

    /// <summary>The body of an answer; none when it is longer than this many bytes: no answer is cut.</summary>
    public static async Task<byte[]?> BodyAsync(HttpContent content, int bound, CancellationToken cancellationToken)
    {
        if (content.Headers.ContentLength > bound)
        {
            return null;
        }

        await using var stream = await content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var read = new MemoryStream();
        var buffer = new byte[81920];
        int count;
        while ((count = await stream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
        {
            if (read.Length + count > bound)
            {
                return null;
            }

            await read.WriteAsync(buffer.AsMemory(0, count), cancellationToken).ConfigureAwait(false);
        }

        return read.ToArray();
    }
}
