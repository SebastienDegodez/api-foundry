using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What a declared response carries: the content of its first declared media type, if any, and every media type it
/// declares, in contract order.
/// </summary>
public sealed record DeclaredContents(DeclaredContent? Content, ValueList<MediaType> MediaTypes)
{
    /// <summary>Whether it describes an event stream (<c>text/event-stream</c>).</summary>
    internal bool DescribesStream() => MediaTypes.Contains(MediaType.EventStream);

    /// <summary>The nominal payload of its content, if any.</summary>
    internal Payload? NominalPayload(ExampleValues values) => Content?.NominalPayload(values);
}
