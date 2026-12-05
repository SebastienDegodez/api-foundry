namespace Foundry.Domain.Contract;

/// <summary>Whether a fact of a contract's shape is gone from the proposed contract or new in it (E1.14). Removed sorts before added.</summary>
public enum ChangeSign
{
    Removed,
    Added,
}

/// <summary>The written form of a <see cref="ChangeSign"/>.</summary>
public static class ChangeSignExtensions
{
    /// <summary>The sign as written: <c>removed</c>.</summary>
    public static string Identifier(this ChangeSign sign) => sign.ToString().ToLowerInvariant();
}
