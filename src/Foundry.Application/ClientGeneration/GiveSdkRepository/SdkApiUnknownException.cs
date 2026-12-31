using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>Refusal: the catalogue holds no API with a contract of the name an SDK repository is given for (EP-007).</summary>
public sealed class SdkApiUnknownException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal, the one of any API the catalogue does not hold; the entry point picks the message.</summary>
    public const string Reason = "ApiNotInCatalogue";

    public ApiName Api { get; } = api;
}
