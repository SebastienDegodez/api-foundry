namespace Foundry.Domain.Design;

/// <summary>A media type, such as <c>application/json</c>.</summary>
public sealed record MediaType(string Value)
{
    /// <summary>The media type of an event stream, a streamed answer.</summary>
    internal static readonly MediaType EventStream = new("text/event-stream");
}
