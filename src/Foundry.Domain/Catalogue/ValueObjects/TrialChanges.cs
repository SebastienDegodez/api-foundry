using System.Text;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a person changes in the request of a reviewed example before trying it on the mock (P1.5): values of its address and its body, never its
/// verb, its headers nor the mock it is sent to. What is not given stays as the example writes it.
/// </summary>
public sealed record TrialChanges(TrialAddressChanges Address, string? Body)
{
    /// <summary>The most kibibytes of a body a person writes.</summary>
    public const int LongestKibibytes = 256;

    private const string BodyName = "body";

    /// <summary>The body to send in place of the one the example writes; refused for an example without body, or when it is too long.</summary>
    public string BodyOn(string written)
    {
        if (Body is null)
        {
            return written;
        }

        if (written.Length == 0)
        {
            throw new TrialValueRefusedException(BodyName);
        }

        return Encoding.UTF8.GetByteCount(Body) <= LongestKibibytes * 1024 ? Body : throw new TrialBodyTooLongException();
    }
}
