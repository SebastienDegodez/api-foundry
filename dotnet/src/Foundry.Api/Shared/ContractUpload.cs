using System.Text;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.Design;

namespace Foundry.Api.Shared;

/// <summary>
/// An uploaded contract file as a contract document named by its file name: refused when the request carries none
/// (<c>ContractFileMissing</c>, 400), and as unreadable (<c>ContractNotReadable</c>, 422) when it is not UTF-8 text.
/// </summary>
internal static class ContractUpload
{
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>
    /// The contract of a multipart request, field <c>contract</c>. The form is read here, not bound by the host, so that a
    /// body past the route's form limit is answered 413 by whichever server runs Foundry.
    /// </summary>
    public static async Task<ContractDocument> DocumentAsync(HttpRequest request, CancellationToken cancellation)
    {
        try
        {
            return await DocumentAsync((await request.ReadFormAsync(cancellation)).Files.GetFile("contract"), cancellation);
        }
        catch (InvalidDataException tooLarge)
        {
            throw new BadHttpRequestException("the contract file is larger than the upload limit", StatusCodes.Status413PayloadTooLarge, tooLarge);
        }
    }

    public static async Task<ContractDocument> DocumentAsync(IFormFile? upload, CancellationToken cancellation)
    {
        if (upload is null)
        {
            throw new ContractFileMissingException();
        }

        try
        {
            return new ContractDocument(upload.FileName, await TextAsync(upload, cancellation));
        }
        catch (DecoderFallbackException notText)
        {
            throw new ContractNotReadableException(notText);
        }
    }

    /// <summary>The file's content read as strict UTF-8; <see cref="DecoderFallbackException"/> when it is not.</summary>
    public static async Task<string> TextAsync(IFormFile upload, CancellationToken cancellation)
    {
        await using var content = upload.OpenReadStream();
        using var reader = new StreamReader(content, StrictUtf8, detectEncodingFromByteOrderMarks: false);
        return await reader.ReadToEndAsync(cancellation);
    }
}

/// <summary>Refusal of a request that names no contract file in its multipart field <c>contract</c>: a bad request.</summary>
internal sealed class ContractFileMissingException() : Exception(Reason)
{
    public const string Reason = "ContractFileMissing";
}

/// <summary>
/// A request the entry point cannot read (a JSON body without its required fields): 400 without body, as JAX-RS answers
/// its <c>BadRequestException</c>.
/// </summary>
internal sealed class MalformedRequestException(string message) : Exception(message);

/// <summary>Refusal of a request that names no digest of the preview it delivers: a bad request (<c>PreviewDigestMissing</c>).</summary>
internal sealed class PreviewDigestMissingException() : Exception(Reason)
{
    public const string Reason = "PreviewDigestMissing";
}
