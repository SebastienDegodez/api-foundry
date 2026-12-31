namespace Foundry.Domain.Catalogue;

/// <summary>What a <c>.proto</c> file says of one of its parts: its comment as written, none when it has none, and whether it is deprecated.</summary>
public sealed record GrpcWords(string? Description, bool Deprecated)
{
    public static GrpcWords None { get; } = new(null, false);
}
