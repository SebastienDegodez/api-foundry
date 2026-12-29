using System.Buffers.Text;
using System.Text;

namespace Foundry.Domain.Access;

/// <summary>
/// The agent a call of API Foundry MCP comes from, as Foundry tells it to the front and reads it back: the key of its person, which names
/// nobody, and its client. It opens nothing by itself: the call must also carry the identity of that very person.
/// </summary>
public sealed record AgentReference
{
    private AgentReference(string personKey, AgentClient client)
    {
        PersonKey = personKey;
        Client = client;
    }

    private string PersonKey { get; }

    public AgentClient Client { get; }

    public string Text => $"{PersonKey}.{Base64Url.EncodeToString(Encoding.UTF8.GetBytes(Client.Id))}";

    public static AgentReference Of(PersonAgent agent) => new(agent.Person.Key, agent.Client);

    /// <summary>The agent this text names; none when it names none.</summary>
    public static AgentReference? Read(string? text) =>
        text?.Split('.') is [{ Length: > 0 } person, { Length: > 0 } client] && ClientOf(client) is { } named ? new AgentReference(person, named) : null;

    /// <summary>The agent of this person it names; none when it is somebody else's.</summary>
    public PersonAgent? For(PersonId person) => person.Key == PersonKey ? new PersonAgent(person, Client) : null;

    private static AgentClient? ClientOf(string encoded) =>
        Base64Url.IsValid(encoded) ? AgentClient.Named(Encoding.UTF8.GetString(Base64Url.DecodeFromChars(encoded))) : null;
}
