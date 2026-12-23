using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The accesses the contract in force declares for an operation (FR-502), any of which opens it, each as its security scheme
/// reads: <c>http bearer</c>, <c>apiKey header X-Api-Key</c>, two joined by <c> + </c> when both are asked for at once. None is
/// <see cref="Unknown"/> to a catalogue that has not read them, nor <see cref="NotServed"/> by an older instance: a contract
/// that declares none says so.
/// </summary>
public sealed record DeclaredAccesses
{
    private readonly ValueList<string> written;
    private readonly Func<ApiName, Exception>? unread;

    private DeclaredAccesses(ValueList<string> written, Func<ApiName, Exception>? unread)
    {
        this.written = written;
        this.unread = unread;
    }

    /// <summary>The catalogue has not read the accesses of the contract yet, or no longer reads it.</summary>
    public static DeclaredAccesses Unknown { get; } = new([], api => new RecetteAccessUnknownException(api));

    /// <summary>The instance is older than the command line and serves no access.</summary>
    public static DeclaredAccesses NotServed { get; } = new([], api => new RecetteAccessNotServedException(api));

    public static DeclaredAccesses Of(ValueList<string> written) => new(written, null);

    /// <summary>
    /// The first access the command line can give; refused with <see cref="RecetteAccessUnsupportedException"/> when it can
    /// give none, <see cref="RecetteAccessUnknownException"/> or <see cref="RecetteAccessNotServedException"/> when none is known.
    /// </summary>
    public RecetteAccess First(ApiName api) =>
        unread is null
            ? written.Select(RecetteAccess.Of).FirstOrDefault(access => access is not null) ?? throw new RecetteAccessUnsupportedException(api, written)
            : throw unread(api);
}
