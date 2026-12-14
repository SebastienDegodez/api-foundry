using System.Text;
using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.Api.Workflows;

/// <summary>
/// An uploaded Arazzo file as an Arazzo document (E3.8): at most <see cref="Largest"/> bytes, refused before it is read
/// when longer, and strict UTF-8; refused with <c>ArazzoNotReadable</c> (422) otherwise, and with
/// <c>ArazzoFileMissing</c> (400) when the request carries no file. Never a server error on what was sent.
/// </summary>
internal static class ArazzoUpload
{
    internal const int Largest = 1_048_576;
    private const string Unnamed = "workflow.arazzo.yaml";

    public static async Task<ArazzoDocument> DocumentAsync(IFormFile? upload, CancellationToken cancellation)
    {
        if (upload is null)
        {
            throw new ArazzoFileMissingException();
        }

        var name = string.IsNullOrWhiteSpace(upload.FileName) ? Unnamed : upload.FileName;
        if (upload.Length > Largest)
        {
            throw new ArazzoNotReadableException(name, ["larger than 1 MiB"]);
        }

        byte[] bytes;
        try
        {
            bytes = await ReadAsync(upload, cancellation);
        }
        catch (IOException)
        {
            throw new ArazzoNotReadableException(name, ["cannot be read"]);
        }

        try
        {
            // UTF-8 that throws on bytes that are no UTF-8 text, made at each call: a field read once keeps its mutants alive.
            return new ArazzoDocument(name, Encoding.GetEncoding("utf-8", EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback).GetString(bytes));
        }
        catch (DecoderFallbackException)
        {
            throw new ArazzoNotReadableException(name, ["not UTF-8 text"]);
        }
    }

    private static async Task<byte[]> ReadAsync(IFormFile upload, CancellationToken cancellation)
    {
        await using var content = upload.OpenReadStream();
        using var bytes = new MemoryStream((int)upload.Length);
        await content.CopyToAsync(bytes, cancellation);
        return bytes.ToArray();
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
