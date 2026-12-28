namespace Foundry.Domain.ContractScores.Contract;

/// <summary>What the contract of an Events API (AsyncAPI) declares that the criteria judge: its messages, and how they travel.</summary>
public sealed record EventContract(EventMessages Messages, EventExchange Exchange) : IDeclaredContract;

/// <summary>The messages of a contract, and the fields of their contents and of their headers.</summary>
public sealed record EventMessages(IReadOnlyList<EventMessage> All, ContractFields Fields)
{
    /// <summary>Those the contract says this of; a contract without message tells nothing.</summary>
    internal Judgement Tell(MessageTrait trait) => Judgement.OfDeclared(All, message => message.Traits.Contains(trait));
}

/// <summary>A message of a contract: where it is, and what the contract says of it.</summary>
public sealed record EventMessage(ContractPlace Place, IReadOnlySet<MessageTrait> Traits) : IPlaced;

/// <summary>
/// What a contract may say of a message: its name and what it is for, the schema of its content, an example this schema accepts,
/// the format of its content, how to follow it from one end to the other, and an identifier that tells a duplicate.
/// </summary>
public enum MessageTrait
{
    Explained,
    Content,
    Example,
    Format,
    Correlation,
    Identifier,
}

/// <summary>How the messages of a contract travel: through its channels, by its operations, on its servers.</summary>
public sealed record EventExchange(EventRoutes Routes, EventBrokers Brokers);

/// <summary>The ways of the messages: the channels, and what the application does on them.</summary>
public sealed record EventRoutes(IReadOnlyList<EventPart> Channels, IReadOnlyList<EventPart> Operations)
{
    /// <summary>The channels the contract describes.</summary>
    internal Judgement DescribedChannels() => Judgement.OfDeclared(Channels, channel => channel.Explained);

    /// <summary>The operations of which the contract says whether they send or receive, and why.</summary>
    internal Judgement ExplainedOperations() => Judgement.OfDeclared(Operations, operation => operation.Explained);
}

/// <summary>A channel or an operation of a contract: where it is, and whether the contract explains it.</summary>
public sealed record EventPart(ContractPlace Place, bool Explained) : IPlaced;

/// <summary>What one connects to: the servers of a contract, and what it says of itself as a whole.</summary>
public sealed record EventBrokers(IReadOnlyList<EventServer> Servers, IReadOnlySet<EventExtra> Extras)
{
    /// <summary>Whether one server at least has its address and its protocol: the places are the servers that lack one.</summary>
    internal Judgement Reachable() => Servers.Any(server => server.Traits.Contains(ServerTrait.Complete))
        ? Judgement.Once(true)
        : new Judgement(new Share(0, 1), [.. Servers.Select(server => server.Place)]);

    /// <summary>The servers of which the contract says how to authenticate.</summary>
    internal Judgement TellTheirAccess() => Judgement.OfDeclared(Servers, server => server.Traits.Contains(ServerTrait.Access));

    /// <summary>Those whose protocol says that it is encrypted, out of those whose protocol says whether it is.</summary>
    internal Judgement Protected() => Judgement.Of(
        [.. Servers.Where(server => server.Traits.Contains(ServerTrait.Clear) || server.Traits.Contains(ServerTrait.Encrypted))],
        server => server.Traits.Contains(ServerTrait.Encrypted));

    /// <summary>Whether the contract gives this.</summary>
    internal Judgement Give(EventExtra extra) => Judgement.Once(Extras.Contains(extra));
}

/// <summary>A server of a contract: its name, and what the contract says of it.</summary>
public sealed record EventServer(ContractPlace Place, IReadOnlySet<ServerTrait> Traits) : IPlaced;

/// <summary>
/// What a contract may say of a server: a complete address and its protocol, how to authenticate, and whether its protocol is
/// encrypted (<c>kafka-secure</c>) or clear (<c>kafka</c>); neither for one that does not tell (<c>nats</c>).
/// </summary>
public enum ServerTrait
{
    Complete,
    Access,
    Encrypted,
    Clear,
}

/// <summary>What a contract may give beside its messages: the third version of AsyncAPI, the settings of its protocol, someone to ask, a licence.</summary>
public enum EventExtra
{
    ThirdVersion,
    Settings,
    Contact,
    Licence,
}
