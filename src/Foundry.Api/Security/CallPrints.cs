using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Foundry.Api.Shared;
using Foundry.Domain.Access;

namespace Foundry.Api.Security;

/// <summary>
/// The print of what a request asks: its method, its address, the team space it names and its content. A form is read field by field, as
/// the same form sent twice has two boundaries. The content stays readable for the route.
/// </summary>
internal static class CallPrints
{
    public static async Task<CallPrint> OfAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Add(hash, request.Method, request.Path.Value, request.QueryString.Value, request.Headers[CallerTeamSpace.Header].ToString(), MediaTypeOf(request));
        await (request.HasFormContentType ? AddFormAsync(hash, request, cancellationToken) : AddBodyAsync(hash, request, cancellationToken));
        return new CallPrint(Convert.ToHexStringLower(hash.GetHashAndReset()));
    }

    /// <summary>The media type without its parameters: the boundary of a form is drawn at each sending.</summary>
    private static string? MediaTypeOf(HttpRequest request) => request.ContentType?.Split(';')[0].Trim().ToLowerInvariant();

    private static async Task AddBodyAsync(IncrementalHash hash, HttpRequest request, CancellationToken cancellationToken)
    {
        request.EnableBuffering();
        await AddAsync(hash, request.Body, cancellationToken);
        request.Body.Position = 0;
    }

    private static async Task AddFormAsync(IncrementalHash hash, HttpRequest request, CancellationToken cancellationToken)
    {
        var form = await FormOfAsync(request, cancellationToken);
        foreach (var (name, values) in form.OrderBy(field => field.Key, StringComparer.Ordinal))
        {
            Add(hash, [name, .. values]);
        }

        foreach (var file in form.Files)
        {
            Add(hash, file.Name, file.FileName);
            await using var content = file.OpenReadStream();
            await AddAsync(hash, content, cancellationToken);
        }
    }

    private static async Task<IFormCollection> FormOfAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await request.ReadFormAsync(cancellationToken);
        }
        catch (InvalidDataException unreadable)
        {
            throw MultipartUpload.Unreadable(unreadable);
        }
    }

    /// <summary>The digest of a content: of a fixed length, it never runs into what follows.</summary>
    private static async Task AddAsync(IncrementalHash hash, Stream content, CancellationToken cancellationToken) =>
        hash.AppendData(await SHA256.HashDataAsync(content, cancellationToken));

    /// <summary>Texts, each after its length and all after their number, so that no two lists of texts read the same.</summary>
    private static void Add(IncrementalHash hash, params string?[] texts)
    {
        Add(hash, texts.Length);
        foreach (var text in texts)
        {
            var bytes = Encoding.UTF8.GetBytes(text ?? string.Empty);
            Add(hash, bytes.Length);
            hash.AppendData(bytes);
        }
    }

    private static void Add(IncrementalHash hash, int number)
    {
        Span<byte> bytes = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32BigEndian(bytes, number);
        hash.AppendData(bytes);
    }
}
