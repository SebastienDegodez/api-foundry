namespace Foundry.Domain.Catalogue;

/// <summary>A message of a <c>.proto</c> file: its full name (<c>.acme.payments.v1.RefundRequest</c>), and what it holds.</summary>
public sealed record GrpcMessage(GrpcNaming Naming, GrpcMembers Members)
{
    /// <summary>What a page writes around a message, and around each name or number it reserves.</summary>
    private const int Wrapping = 100;

    public string Name() => Naming.Name;

    /// <summary>The characters a page writes of it, then of each of its fields.</summary>
    internal IEnumerable<long> Weights() =>
        Members.Shown().Select(field => field.Weight()).Prepend(Naming.Weight() + Wrapping + Members.Reserved.Sum(reserved => (long)reserved.Length + Wrapping));
}
