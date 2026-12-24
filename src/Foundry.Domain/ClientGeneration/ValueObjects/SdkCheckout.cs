using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>An SDK repository as a clone holds it (EP-007): what its manifest says its code was generated from, and what it generates with.</summary>
public sealed record SdkCheckout(SdkBuild Held, SdkToolchain Toolchain)
{
    public ApiName Api => Held.Contract.Name;

    /// <summary>Refused with <see cref="SdkCheckoutOfAnotherApiException"/> when the repository is the SDK of another API.</summary>
    public void Require(ApiName api)
    {
        if (Api != api)
        {
            throw new SdkCheckoutOfAnotherApiException(api, Api);
        }
    }

    /// <summary>Whether its code is already what its Kiota writes from this version of the contract: nothing to generate.</summary>
    public bool IsOn(ApiVersion version) => Held == new SdkBuild(new ApiIdentity(Api, version), Toolchain.Generator);
}
