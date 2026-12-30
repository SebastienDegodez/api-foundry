namespace Foundry.Domain.Catalogue;

/// <summary>The full name of a gRPC service, by which Microcks names its API and a client calls it (<c>acme.payments.v1.RefundService</c>).</summary>
public sealed record GrpcServiceName(string Value)
{
    /// <summary>
    /// A type as a file of the package of the service writes it: <c>RefundRequest</c> for one of its package, <c>acme.common.v1.Money</c> for
    /// one of another; a type without package keeps the dot that tells it from one of this package.
    /// </summary>
    public string Shown(string type)
    {
        ArgumentNullException.ThrowIfNull(type);
        var package = "." + Value[..(Value.LastIndexOf('.') + 1)];
        if (package.Length > 1 && type.StartsWith(package, StringComparison.Ordinal))
        {
            return type[package.Length..];
        }

        return type.LastIndexOf('.') > 0 ? type[1..] : type;
    }

    /// <summary>
    /// Whether it is a later version of this other service: the same name in the same package but for its last name, which numbers both
    /// (<c>acme.payments.v2.RefundService</c> after <c>acme.payments.v1.RefundService</c>, and <c>v1</c> after <c>v1beta2</c>). A package
    /// whose last name is no version is that of no version of another service.
    /// </summary>
    public bool IsLaterThan(GrpcServiceName other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Named() == other.Named() && PackageVersion.Of(LastOfPackage()) is { } version && PackageVersion.Of(other.LastOfPackage()) is { } former && version.CompareTo(former) > 0;
    }

    /// <summary>The package but its last name, and the name of the service.</summary>
    private (string Package, string Service) Named() => (string.Join('.', Value.Split('.').SkipLast(2)), Value.Split('.')[^1]);

    private string LastOfPackage() => Value.Split('.').SkipLast(1).LastOrDefault(string.Empty);

    /// <summary>The method as a client calls it (<c>acme.payments.v1.RefundService/CreateRefund</c>).</summary>
    internal string PathOf(string method) => Value + "/" + method;
}
