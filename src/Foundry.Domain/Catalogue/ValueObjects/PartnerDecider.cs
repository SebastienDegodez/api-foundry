namespace Foundry.Domain.Catalogue;

/// <summary>
/// The person of the owner team who opened or closed an API to a partner company, as the decision is traced (FR-601, Q1:
/// any member of the owner team): the name of their identity, never empty.
/// </summary>
public sealed record PartnerDecider
{
    public PartnerDecider(string name)
    {
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("A decision names who made it", nameof(name)) : name.Trim();
    }

    public string Name { get; }
}
