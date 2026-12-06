using System.Text;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.Design;

namespace Foundry.Api.Shared;

/// <summary>Turns an uploaded contract file into a contract document.</summary>
internal static class ContractUpload
{
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>
    /// The uploaded contract, multipart field <c>contract</c>, its text as it is; refused when the request carries no file
    /// (<see cref="ContractFileMissingException"/>, 400), as too large (413) past the route's form limit, and as unreadable
    /// (<see cref="ContractNotReadableException"/>, 422) when it is not UTF-8 text. The form is read here, not bound by the
    /// host, so that a body past the limit is answered 413 by whichever server runs Foundry.
    /// </summary>
    public static async Task<ContractDocument> DocumentAsync(HttpRequest request, CancellationToken cancellation)
    {
        if (!request.HasFormContentType || await FormAsync(request, cancellation) is not { } form || form.Files.GetFile("contract") is not { } upload)
        {
            throw new ContractFileMissingException();
        }

        using var content = new MemoryStream();
        await upload.CopyToAsync(content, cancellation);
        try
        {
            return new ContractDocument(upload.FileName, StrictUtf8.GetString(content.GetBuffer(), 0, (int)content.Length));
        }
        catch (DecoderFallbackException notText)
        {
            throw new ContractNotReadableException(notText);
        }
    }

    private static async Task<IFormCollection> FormAsync(HttpRequest request, CancellationToken cancellation)
    {
        try
        {
            return await request.ReadFormAsync(cancellation);
        }
        catch (InvalidDataException tooLarge)
        {
            throw new BadHttpRequestException("the contract file is larger than the upload limit", StatusCodes.Status413PayloadTooLarge, tooLarge);
        }
    }
}
