using Microsoft.AspNetCore.Mvc;

namespace Foundry.Api.Shared;

/// <summary>
/// The multipart form of an upload, read in the handler (no form binding, hence no antiforgery) under the 10 MB request
/// body Quarkus took by default: another body is none (the route answers 415), and past the limit the read is a 413.
/// </summary>
internal static class MultipartUpload
{
    /// <summary>The largest upload, the 10 MB request body Quarkus took by default.</summary>
    public const long Largest = 10 * 1024 * 1024;

    /// <summary>The request size and form limits of an upload route.</summary>
    public static TBuilder WithUploadLimits<TBuilder>(this TBuilder route)
        where TBuilder : IEndpointConventionBuilder =>
        route.WithMetadata(new RequestSizeLimitAttribute(Largest), new RequestFormLimitsAttribute { MultipartBodyLengthLimit = Largest });

    /// <summary>The multipart form of the request; none when the body is no multipart form.</summary>
    public static async Task<IFormCollection?> FormOf(HttpRequest request)
    {
        if (!request.HasFormContentType || !request.ContentType!.StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        try
        {
            return await request.ReadFormAsync(request.HttpContext.RequestAborted);
        }
        catch (InvalidDataException tooLarge)
        {
            throw new BadHttpRequestException("the upload is larger than its limit", StatusCodes.Status413PayloadTooLarge, tooLarge);
        }
    }

    /// <summary>A text field of the form, if sent.</summary>
    public static string? Field(this IFormCollection form, string name) => form.TryGetValue(name, out var value) ? value.ToString() : null;
}
