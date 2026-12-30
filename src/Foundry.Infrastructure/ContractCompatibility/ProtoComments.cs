namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// The comments of the <c>.proto</c> files of a gRPC contract, by the full name of what holds a part and the name of this part: <c>protoc</c>
/// leaves them out of the descriptor Microcks keeps, which gives everything else. As <c>protoc</c> attaches them, the comment of a part is the
/// one right above it, without an empty line between, else the one that follows it on its line. Between two parts of a line, where
/// <c>protoc</c> gives it to neither, it is of the second.
/// </summary>
internal sealed class ProtoComments
{
    private readonly Dictionary<(string Holder, string Name), string> comments = [];

    internal static ProtoComments Of(IEnumerable<string> texts)
    {
        var read = new ProtoComments();
        foreach (var text in texts)
        {
            new ProtoCommentReader(text, read).Read();
        }

        return read;
    }

    /// <summary>What the files say of this part of this message, enumeration or service, or of a type of this package; none when they say nothing.</summary>
    internal string? Of(string holder, string name) => comments.GetValueOrDefault((holder, name));

    /// <summary>Keeps the comment of this part, unless it has one or this one is empty.</summary>
    internal void Add(string holder, string name, string comment)
    {
        if (comment.Length > 0)
        {
            comments.TryAdd((holder, name), comment);
        }
    }
}
