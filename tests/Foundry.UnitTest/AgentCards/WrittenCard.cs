using System.Text;
using System.Text.Json.Nodes;

namespace Foundry.UnitTest.AgentCards;

/// <summary>A card of the agent of claims as its team writes it, valid, then changed field by field.</summary>
internal static class WrittenCard
{
    internal const string Valid = """
        {
          "name": "Agent sinistres", "description": "Déclare un sinistre et suit son avancement.", "version": "1.0.0",
          "supportedInterfaces": [{ "url": "https://sinistres.example.com/agent", "protocolBinding": "JSONRPC", "protocolVersion": "1.0" }],
          "capabilities": {}, "defaultInputModes": ["text/plain"], "defaultOutputModes": ["application/json"],
          "skills": [{ "id": "declarer-un-sinistre", "name": "Déclarer un sinistre", "description": "Crée une déclaration.", "tags": ["sinistre"] }]
        }
        """;

    /// <summary>The valid card with this field written so, in JSON, or without it (« absent »).</summary>
    internal static string With(string field, string value)
    {
        var card = JsonNode.Parse(Valid)!.AsObject();
        card.Remove(field);
        if (value != "absent")
        {
            card.Add(field, JsonNode.Parse(value));
        }

        return card.ToJsonString();
    }

    /// <summary>The valid card, made of this many bytes by the spaces after it.</summary>
    internal static string Of(int bytes) => Valid + new string(' ', bytes - Encoding.UTF8.GetByteCount(Valid));
}
