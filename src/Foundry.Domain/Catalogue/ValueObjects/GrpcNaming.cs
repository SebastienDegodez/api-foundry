namespace Foundry.Domain.Catalogue;

/// <summary>
/// The name of a part of a <c>.proto</c> file, and what the file says of it. A message and an enumeration are named in full, after a dot
/// (<c>.acme.common.v1.Money</c>), as a field names them; a method, a field and a value by their name alone.
/// </summary>
public sealed record GrpcNaming(string Name, GrpcWords Words)
{
    /// <summary>The characters a page writes of it.</summary>
    internal long Weight() => Name.Length + (Words.Description?.Length ?? 0);
}
