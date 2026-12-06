using System.Text;
using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.Api.Workflows;

/// <summary>
/// An uploaded Arazzo file as an Arazzo document (E3.8), Java's <c>ArazzoUpload</c>: at most <see cref="Largest"/> bytes,
/// read through a stream that stops one byte past, and strict UTF-8; refused with <c>ArazzoNotReadable</c> (422) otherwise,
/// and with <c>ArazzoFileMissing</c> (400) when the request carries no file. Never a server error on what was sent.
/// </summary>
internal static class ArazzoUpload
{
    internal const int Largest = 1_048_576;
    private const string Unnamed = "workflow.arazzo.yaml";
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public static async Task<ArazzoDocument> DocumentAsync(IFormFile? upload, CancellationToken cancellation)
    {
        if (upload is null)
        {
            throw new ArazzoFileMissingException();
        }

        var name = string.IsNullOrWhiteSpace(upload.FileName) ? Unnamed : upload.FileName;
        byte[] bytes;
        try
        {
            bytes = await ReadAsync(upload, cancellation);
        }
        catch (IOException)
        {
            throw new ArazzoNotReadableException(name, ["cannot be read"]);
        }

        if (bytes.Length > Largest)
        {
            throw new ArazzoNotReadableException(name, ["larger than 1 MiB"]);
        }

        try
        {
            return new ArazzoDocument(name, StrictUtf8.GetString(bytes));
        }
        catch (DecoderFallbackException)
        {
            throw new ArazzoNotReadableException(name, ["not UTF-8 text"]);
        }
    }

    /// <summary>At most one byte past the largest document.</summary>
    private static async Task<byte[]> ReadAsync(IFormFile upload, CancellationToken cancellation)
    {
        await using var content = upload.OpenReadStream();
        var buffer = new byte[Largest + 1];
        var read = await content.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, cancellation);
        return buffer[..read];
    }
}

/// <summary>
/// Refusal of a request that carries no Arazzo document in its multipart field <c>arazzo</c>: a bad request, never a server
/// error.
/// </summary>
internal sealed class ArazzoFileMissingException() : Exception(Reason)
{
    public const string Reason = "ArazzoFileMissing";
}
