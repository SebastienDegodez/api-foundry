namespace Foundry.Domain.Design;

/// <summary>
/// What the mock of Microcks would not send as it is written, in a message it holds (E1.11): a content it reads as a template, or
/// as an expression on a request nobody made, for which it sends nothing; a header it reads as a template, or cuts at each comma.
/// </summary>
public static class MessageSending
{
    private const string Template = "{{";
    private const char Separator = ',';

    private static readonly string[] Expressions = [Template, "request.", "response."];

    /// <summary>Why a content, as JSON text, would not be sent as it is; none when it is.</summary>
    public static GapReason? OfContent(string json) =>
        Expressions.Any(expression => json.Contains(expression, StringComparison.Ordinal)) ? GapReason.ReadByMicrocks : null;

    /// <summary>Why the value of a header would not be sent as it is; none when it is.</summary>
    public static GapReason? OfHeader(string value)
    {
        if (value.Contains(Template, StringComparison.Ordinal))
        {
            return GapReason.ReadByMicrocks;
        }

        return value.Contains(Separator, StringComparison.Ordinal) ? GapReason.HeaderSplit : null;
    }
}
