using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a search finds the methods of a gRPC service by (FR-106): the fields of the messages they take and give and of those these lead to, each found by
/// itself, then the names of these messages and of the enumerations they name, as their page writes them, and their description, by which the method is found.
/// The names of a service are bounded (<see cref="SearchAllowance"/>), the fields of the message sent and of the one received before those of any other.
/// </summary>
public sealed class GrpcSearch(GrpcServiceName service, GrpcTypes types)
{
    /// <summary>The names of each of these methods, in their order, each once.</summary>
    public IReadOnlyList<SearchedNames> NamesOf(IReadOnlyList<GrpcMethod> methods)
    {
        ArgumentNullException.ThrowIfNull(methods);
        var read = new SearchAllowance().Shared([.. methods.Select(LinesOf)]);
        return [.. methods.Zip(read, Names)];
    }

    private SearchedNames Names(GrpcMethod method, IReadOnlyList<SearchedLine> read)
    {
        var named = read.Select(line => line.Type).Prepend(NameOf(method.Exchange.Received.Type)).Prepend(NameOf(method.Exchange.Sent.Type)).Where(name => name.Length > 0);
        return new([.. read.Select(line => line.Name).Distinct()], [.. named.Distinct(), .. method.Naming.Words.Said()]);
    }

    private SearchedLines LinesOf(GrpcMethod method)
    {
        var (sent, received) = (GrpcMessages.Reached(types, method.Exchange.Sent.Type), GrpcMessages.Reached(types, method.Exchange.Received.Type));
        return new(Fields(sent.Take(1).Concat(received.Take(1))), Fields(sent.Skip(1).Concat(received.Skip(1))));
    }

    private IEnumerable<SearchedLine> Fields(IEnumerable<GrpcMessage> messages) =>
        messages.SelectMany(message => message.Members.Shown()).Select(field => new SearchedLine(field.Naming.Name, NameOf(field.Type()))).Distinct();

    /// <summary>The name of a message or of an enumeration of the contract; empty for a scalar and for a type Google gives, which every contract names.</summary>
    private string NameOf(string type) => GrpcScalar.Is(type) || GrpcWellKnown.Is(type) ? string.Empty : service.Shown(type);
}
