using System.Globalization;

namespace Foundry.Domain.Design;

/// <summary>One call an API may take, and whether its flow is bound to that API (E2.4, E2.18).</summary>
public sealed record CoverageCall(ObservedCall Call, CallAttachment Attachment)
{
    internal bool Bound() => Attachment == CallAttachment.Bound;

    /// <summary>The status code of its response, as the exchange kept it.</summary>
    internal int Status() => int.Parse(Call.Response.Status, NumberStyles.None, CultureInfo.InvariantCulture);
}
