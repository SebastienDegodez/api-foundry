using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Refusal: the SDK repository of an API is initialised by a member of its owner team alone (EP-007 AC-05): the caller belongs
/// to none of its teams, the API has none (common, or of an unknown owner), or the catalogue does not hold it.
/// </summary>
public sealed class SdkInitialisationReservedToOwnerTeamException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkInitialisationReservedToOwnerTeam";

    public ApiName Api { get; } = api;
}
