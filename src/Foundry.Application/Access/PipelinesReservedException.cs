using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Refusal: only who manages this API in the team that owns it, or an administrator of the instance, decides which pipelines read its contract (EP-007); the same for an API that does not exist.</summary>
public sealed class PipelinesReservedException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PipelinesReserved";

    public ApiName Api { get; } = api;
}
