using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Refusal: the last pass kept no guide of that name for the API.</summary>
public sealed class ApiGuideNotFoundException(ApiName api, string guide) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ApiGuideNotFound";

    public ApiName Api { get; } = api;

    public string Guide { get; } = guide;
}
