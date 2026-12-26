using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>Refusal: the team space still owns these APIs, to transfer to another one before it is archived (A2.2).</summary>
public sealed class SpaceOwnsApisException(TeamSpaceId space, ApisToTransfer apis) : Exception(ReasonOf(apis))
{
    /// <summary>The reason code when it owns one API; the entry point picks the message.</summary>
    public const string One = "SpaceOwnsOneApi";

    /// <summary>The reason code when it owns several.</summary>
    public const string Several = "SpaceOwnsApis";

    /// <summary>The reason code when all are private to the space, so that none is named (A5.2).</summary>
    public const string Private = "SpaceOwnsPrivateApis";

    /// <summary>The reason code when some may be named and others are private to the space.</summary>
    public const string PrivateToo = "SpaceOwnsPrivateApisToo";

    public TeamSpaceId Space { get; } = space;

    public ApisToTransfer Apis { get; } = apis;

    private static string ReasonOf(ApisToTransfer apis) => (apis.Told.Count, apis.Untold) switch
    {
        (0, _) => Private,
        (_, > 0) => PrivateToo,
        (1, _) => One,
        _ => Several,
    };
}
