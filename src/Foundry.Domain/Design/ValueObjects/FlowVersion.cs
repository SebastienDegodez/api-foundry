namespace Foundry.Domain.Design;

/// <summary>
/// The version of the service of a flow, observed (<c>service.version</c>) or declared by the label
/// <c>foundry-service-version</c> (E2.4): compared as written, spaces around it aside. <c>v2</c> is not <c>2</c>.
/// </summary>
public sealed record FlowVersion
{
    public FlowVersion(string value)
    {
        Value = value.Trim();
    }

    public string Value { get; }
}
