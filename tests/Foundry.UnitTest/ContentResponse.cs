using Foundry.Domain.Design;

namespace Foundry.UnitTest;

/// <summary>
/// A declared response as the contracts of the tests write it: its status and the content of its only media type, if any,
/// as the OpenAPI reader gives a response that declares one media type.
/// </summary>
internal static class ContentResponse
{
    public static ResponseSpecification Of(string status, DeclaredContent? content) =>
        new(status, content, content is null ? [] : [content.MediaType]);
}
