using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The version in force and the version proposed, compared with it (FR-301): « v2.4.1 → v3.0.0 ».</summary>
public sealed record ComparedVersions(ApiVersion Current, ApiVersion Proposed)
{
    /// <summary>Whether this version is one of these two.</summary>
    public bool Includes(ApiVersion version) => version == Current || version == Proposed;

    /// <summary>Whether the version proposed is numbered before the one in force: the fix of an older major, never told of names.</summary>
    internal bool GoBack() => NumberedVersion.Precedes(Proposed, Current);

    /// <summary>
    /// The version a call of this operation, counted under <paramref name="counted"/>, called (Q4): the one of these two
    /// whose major the version prefix of its path names, else the version it was counted under.
    /// </summary>
    public ApiVersion Called(OperationKey operation, ApiVersion counted) =>
        VersionMajor.OfPath(operation) is { } major ? new[] { Current, Proposed }.FirstOrDefault(major.Names) ?? counted : counted;
}
