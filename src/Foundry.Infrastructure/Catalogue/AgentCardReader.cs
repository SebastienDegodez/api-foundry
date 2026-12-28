using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>Adapter of <see cref="IAgentCardReaderGateway"/>: strict JSON, neither comment nor trailing comma, nothing after the card.</summary>
internal sealed class AgentCardReader : IAgentCardReaderGateway
{
    public AgentCard Read(string written)
    {
        try
        {
            using var document = JsonDocument.Parse(written);
            return new AgentCard(ValueOf(document.RootElement));
        }
        catch (JsonException broken)
        {
            return new AgentCard(new CardValue.NotJson((broken.LineNumber ?? 0) + 1));
        }
    }

    private static CardValue ValueOf(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => new CardValue.Text(TextOf(element)),
        JsonValueKind.Array => new CardValue.Items([.. element.EnumerateArray().Select(ValueOf)]),
        JsonValueKind.Object => new CardValue.Members([.. element.EnumerateObject().Select(member => new CardMember(NameOf(member), ValueOf(member.Value)))]),
        _ => CardValue.Other,
    };

    /// <summary>The text of a string; as it is escaped when half a character makes it no text (<c>\ud800</c>).</summary>
    private static string TextOf(JsonElement text)
    {
        try
        {
            return text.GetString()!;
        }
        catch (InvalidOperationException)
        {
            return text.GetRawText().Trim('"');
        }
    }

    private static string NameOf(JsonProperty member)
    {
        try
        {
            return member.Name;
        }
        catch (InvalidOperationException)
        {
            return string.Empty;
        }
    }
}
