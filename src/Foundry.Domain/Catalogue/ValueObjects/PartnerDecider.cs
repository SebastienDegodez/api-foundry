namespace Foundry.Domain.Catalogue;

/// <summary>
/// The person who decided about a partner company, as the decision is traced: an administrator of the owner team who opened or
/// closed an API to it (FR-601, Q1), or the administrator of the instance who declared it (FR-603). The name of their
/// identity, never empty.
/// </summary>
public sealed record PartnerDecider
{
    public PartnerDecider(string name)
    {
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("A decision names who made it", nameof(name)) : name.Trim();
    }

    public string Name { get; }
}
