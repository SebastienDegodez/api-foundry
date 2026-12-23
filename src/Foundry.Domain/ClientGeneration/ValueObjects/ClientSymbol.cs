namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// A piece of the client a change touches, as the generator named it (FR-505): a type (<c>Order_status</c>) and its member
/// (<c>PENDING</c>), empty for the type itself.
/// </summary>
public sealed record ClientSymbol(string Type, string Member)
{
    private const int Sure = 2;
    private const int Likely = 1;

    /// <summary>How surely the words of the compiler are about it: the type and its member named by the message, else either of them held by the message or the code; 0 for neither.</summary>
    internal int NamedBy(CompilerWords words)
    {
        if (Member.Length == 0)
        {
            return words.Hold(Type) ? Likely : 0;
        }
        if (!words.Hold(Member))
        {
            return 0;
        }
        return words.Name(Member) && words.Name(Type) ? Sure : Likely;
    }
}
