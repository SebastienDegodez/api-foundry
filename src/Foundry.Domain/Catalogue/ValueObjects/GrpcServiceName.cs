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

    /// <summary>The method as a client calls it (<c>acme.payments.v1.RefundService/CreateRefund</c>).</summary>
    internal string PathOf(string method) => Value + "/" + method;
}
