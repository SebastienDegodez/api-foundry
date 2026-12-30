namespace Foundry.Domain.Catalogue;

/// <summary>
/// The gRPC services the catalogue holds and those the <c>.proto</c> files of a pull request declare, by full name: the version of a gRPC
/// service is in its package, so that Microcks names each version as another API. Two services are linked only when their names say that one
/// is a version of the other (<see cref="GrpcServiceName.IsLaterThan"/>), never by what they hold.
/// </summary>
public sealed record GrpcServiceVersions(IReadOnlyCollection<GrpcServiceName> Held, IReadOnlyCollection<GrpcServiceName> Declared)
{
    /// <summary>
    /// The next version of this service the files declare, the closest one: one the catalogue does not hold yet, or that this very pull
    /// request already proposed (<paramref name="proposed"/>), Microcks holding it since; compared with the last version before it alone.
    /// None when they declare none.
    /// </summary>
    public GrpcServiceName? NextOf(GrpcServiceName service, GrpcServiceName? proposed) => Declared
        .Where(declared => declared.IsLaterThan(service) && (declared == proposed || !Held.Contains(declared)))
        .Where(declared => !Held.Any(held => declared.IsLaterThan(held) && held.IsLaterThan(service)))
        .Order(Earliest)
        .FirstOrDefault();

    private static Comparer<GrpcServiceName> Earliest { get; } =
        Comparer<GrpcServiceName>.Create((one, other) => other.IsLaterThan(one) ? -1 : Convert.ToInt32(one.IsLaterThan(other)));
}
