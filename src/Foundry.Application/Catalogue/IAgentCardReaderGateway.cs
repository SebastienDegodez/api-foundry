using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>Port: reads the JSON of the card of an agent; what it holds is not checked (<see cref="AgentCard.Faults"/>).</summary>
public interface IAgentCardReaderGateway
{
    /// <summary>The card this text declares; one that is not JSON says where its reading stopped (<see cref="CardValue.NotJson"/>).</summary>
    AgentCard Read(string written);
}
