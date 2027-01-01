using Foundry.Application.ContractAudits.Published;
using System.Text;
using Foundry.Application.ContractAudits;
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
    public static async Task<ContractDocument> DocumentAsync(HttpRequest request, CancellationToken cancellation) =>
        await DocumentAsync((await MultipartUpload.AnyFormOf(request)).Files.GetFile("contract"), cancellation);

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
/// A request the entry point cannot read: a field it must name missing, blank or out of its values (a JSON body without its
/// required fields, a query parameter outside the values it takes): <c>MalformedRequest</c> (400), naming those fields as the
/// request names them.
/// </summary>
internal sealed class MalformedRequestException(params string[] fields) : Exception(Reason)
{
    public const string Reason = "MalformedRequest";

    /// <summary>The fields the request did not give a valid value, as the request names them.</summary>
    public IReadOnlyList<string> Fields { get; } = fields;

    /// <summary>A field the request must give, not blank: <see cref="MalformedRequestException"/> naming it otherwise.</summary>
    public static string Required(string? value, string field)
    {
        RequireGiven((field, value));
        return value!;
    }

    /// <summary>Refuses a request that leaves any of these fields out or blank, naming each one it leaves so.</summary>
    public static void RequireGiven(params (string Field, string? Value)[] fields) =>
        Refuse([.. fields.Where(field => string.IsNullOrWhiteSpace(field.Value)).Select(field => field.Field)]);

    /// <summary>Refuses a request that leaves any of these fields out, naming each one it leaves out; a blank one is given.</summary>
    public static void RequireNamed(params (string Field, string? Value)[] fields) =>
        Refuse([.. fields.Where(field => field.Value is null).Select(field => field.Field)]);

    /// <summary>Whether this field is asked: not when absent or empty, and refused when it says neither <c>true</c> nor <c>false</c>.</summary>
    public static bool Flag(string? value, string field) =>
        !string.IsNullOrEmpty(value) && (bool.TryParse(value, out var asked) ? asked : throw new MalformedRequestException(field));

    private static void Refuse(string[] missing)
    {
        if (missing.Length > 0)
        {
            throw new MalformedRequestException(missing);
        }
    }
}
