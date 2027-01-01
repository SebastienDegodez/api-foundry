using Microsoft.AspNetCore.Mvc;

namespace Foundry.Api.Shared;

/// <summary>
/// The multipart form of an upload, read in the handler (no form binding, hence no antiforgery) under a 10 MB request
/// body: another body is refused (415), and past the limit the read is a 413.
/// </summary>
internal static class MultipartUpload
{
    /// <summary>The largest upload, a 10 MB request body.</summary>
    public const long Largest = 10 * 1024 * 1024;

    /// <summary>The request size and form limits of an upload route.</summary>
    public static TBuilder WithUploadLimits<TBuilder>(this TBuilder route)
        where TBuilder : IEndpointConventionBuilder =>
        route.WithMetadata(new RequestSizeLimitAttribute(Largest), new RequestFormLimitsAttribute { MultipartBodyLengthLimit = Largest });

    /// <summary>The multipart form of the request; a body that is no multipart form is refused.</summary>
    public static Task<IFormCollection> FormOf(HttpRequest request) =>
        request.ContentType?.StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase) == true ? AnyFormOf(request) : throw OtherContent();

    /// <summary>The form of the request, multipart or URL-encoded; any other body is refused.</summary>
    public static async Task<IFormCollection> AnyFormOf(HttpRequest request)
    {
        if (!request.HasFormContentType)
        {
            throw OtherContent();
        }

        try
        {
            var form = await request.ReadFormAsync(request.HttpContext.RequestAborted);
            ReceivedSizes.Of(request.HttpContext).Hold(form);
            return form;
        }
        catch (InvalidDataException unreadable)
        {
            throw Unreadable(unreadable);
        }
    }

    /// <summary>
    /// A form the host could not read: 413 when the body passed the route's length limit, 400 for any other broken form
    /// (no boundary, too many fields, a field too long).
    /// </summary>
    public static BadHttpRequestException Unreadable(InvalidDataException unreadable) =>
        unreadable.Message.StartsWith("Multipart body length limit", StringComparison.Ordinal) ? TooLarge(unreadable) : Broken(unreadable);

    /// <summary>A body of a type of content the operation does not read.</summary>
    // Stryker disable once String : exception message, answered 415 without its text
    public static BadHttpRequestException OtherContent() => new("the body is of another type of content", StatusCodes.Status415UnsupportedMediaType);

    // Stryker disable once String : exception message, answered 413 without its text
    private static BadHttpRequestException TooLarge(InvalidDataException unreadable) => new("the upload is larger than its limit", StatusCodes.Status413PayloadTooLarge, unreadable);

    // Stryker disable once String : exception message, answered 400 without its text
    private static BadHttpRequestException Broken(InvalidDataException unreadable) => new("the form cannot be read", StatusCodes.Status400BadRequest, unreadable);

    /// <summary>A text field of the form, if sent.</summary>
    public static string? Field(this IFormCollection form, string name) => form.TryGetValue(name, out var value) ? value.ToString() : null;
}
