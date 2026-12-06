using System.Text;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.Design;

namespace Foundry.Api.Shared;

/// <summary>Turns an uploaded contract file into a contract document.</summary>
internal static class ContractUpload
{
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>
    /// The uploaded contract, its text as it is; refused when the request carries no file
    /// (<see cref="ContractFileMissingException"/>, 400), and as unreadable (<see cref="ContractNotReadableException"/>, 422)
    /// when it is not UTF-8 text.
    /// </summary>
    public static async Task<ContractDocument> DocumentAsync(IFormFile? upload, CancellationToken cancellation)
    {
        if (upload is null)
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
}
