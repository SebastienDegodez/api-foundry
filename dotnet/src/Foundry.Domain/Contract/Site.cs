using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>The operation or the component of a contract a finding is about (E1.9).</summary>
public sealed record Site
{
    /// <summary>The reason given when a site has no name.</summary>
    public const string NeedsName = "site-needs-name";

    public Site(string name, SiteKind kind)
    {
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException(NeedsName, nameof(name)) : name;
        Kind = kind;
    }

    public string Name { get; }

    public SiteKind Kind { get; }

    public static Site Operation(OperationKey operation) => new(operation.Value, SiteKind.Operation);

    public static Site Component(string reference) => new(reference, SiteKind.Component);
}
