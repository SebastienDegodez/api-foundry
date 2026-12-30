using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The version in force and the version proposed, compared with it (FR-301): « v2.4.1 → v3.0.0 ».</summary>
public sealed record ComparedVersions
{
    private readonly NamedVersion proposed;

    public ComparedVersions(ApiVersion current, ApiVersion proposed)
    {
        Current = current;
        this.proposed = new NamedVersion(proposed, null);
    }

    public ApiVersion Current { get; }

    public ApiVersion Proposed => proposed.Version;

    /// <summary>
    /// The name of the API in the version proposed, when that version bears another one: that of a gRPC service, whose version is in its
    /// package (<c>acme.payments.v2.RefundService</c>); none when it keeps the name of the API compared.
    /// </summary>
    public ApiName? ProposedAs
    {
        get => proposed.Name;
        init => proposed = proposed with { Name = value };
    }

    public void Deconstruct(out ApiVersion current, out ApiVersion proposing) => (current, proposing) = (Current, Proposed);

    /// <summary>Whether the version proposed is numbered before the one in force: the fix of an older major, never told of names.</summary>
    internal bool GoBack() => NumberedVersion.Precedes(Proposed, Current);

    /// <summary>
    /// The version a call of this operation, counted under <paramref name="counted"/>, called (Q4): the one of these two
    /// whose major the version prefix of its path names, else the version it was counted under.
    /// </summary>
    public ApiVersion Called(OperationKey operation, ApiVersion counted) =>
        VersionMajor.OfPath(operation) is { } major ? new[] { Current, Proposed }.FirstOrDefault(major.Names) ?? counted : counted;
}

/// <summary>A version proposed, and the name it bears when it is not that of the version in force.</summary>
internal sealed record NamedVersion(ApiVersion Version, ApiName? Name);
