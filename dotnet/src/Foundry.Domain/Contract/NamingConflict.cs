using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>The spellings of one name a contract writes in more than one way (<c>orderId</c>, <c>order_id</c>) (E1.9).</summary>
public sealed record NamingConflict(ValueList<PropertyName> Spellings)
{
    private const string Separator = " / ";

    /// <summary>The spellings, in order of first use: <c>orderId / order_id</c>.</summary>
    public string Joined() => string.Join(Separator, Spellings.Select(name => name.Spelling));

    public Locations Locations() => new(Spellings.Select(name => name.Location));
}
