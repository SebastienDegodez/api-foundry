using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>Refusal: the repository the command runs in is the SDK of another API (EP-007). Nothing is written.</summary>
public sealed class SdkCheckoutOfAnotherApiException(ApiName asked, ApiName held) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkCheckoutOfAnotherApi";

    public ApiName Asked { get; } = asked;

    public ApiName Held { get; } = held;
}
