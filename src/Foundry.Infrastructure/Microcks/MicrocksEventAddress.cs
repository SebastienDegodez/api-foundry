using Foundry.Toolkit.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The channel on which Microcks sends the messages of an operation of an Events API, as its senders write it: the name of the operation
/// without its action, or the first of its paths that has a parameter once it sends by the parts of the address, each parameter replaced by
/// the value of the message.
/// </summary>
internal sealed class MicrocksEventAddress
{
    private const string ByParts = "URI_PARTS";
    private static readonly string[] Actions = ["SUBSCRIBE ", "PUBLISH ", "SEND ", "RECEIVE "];

    private readonly string written;

    private MicrocksEventAddress(string written)
    {
        this.written = written;
    }

    internal static MicrocksEventAddress Of(JsonTree operation)
    {
        var parted = operation.Path("dispatcher").AsText(string.Empty) == ByParts
            ? operation.Path("resourcePaths").Elements().Select(path => path.AsText(string.Empty)).FirstOrDefault(path => path.Contains('{'))
            : null;
        var name = operation.Path("name").AsText(string.Empty);
        return new(parted ?? name[(Actions.FirstOrDefault(action => name.StartsWith(action, StringComparison.Ordinal))?.Length ?? 0)..]);
    }

    /// <summary>The channel for the parts of a message (<c>/region=eu</c>); none when one of its parameters has no value.</summary>
    internal string? With(string parts)
    {
        var address = parts.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(part => part.Split('=')).Where(part => part.Length > 1)
            .Aggregate(written, (channel, part) => channel.Replace("{" + part[0] + "}", Encoded(part[1]), StringComparison.Ordinal));
        return address.Contains('{') ? null : address;
    }

    /// <summary>The value as <c>java.net.URLEncoder</c>, which the senders of Microcks call, writes it: it differs from .NET on the space, <c>*</c> and <c>~</c>.</summary>
    private static string Encoded(string value) => Uri.EscapeDataString(value)
        .Replace("%20", "+", StringComparison.Ordinal).Replace("%2A", "*", StringComparison.Ordinal).Replace("~", "%7E", StringComparison.Ordinal);
}
