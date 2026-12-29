using System.Security.Cryptography;
using System.Text;
using Foundry.Domain.Access;

namespace Foundry.Infrastructure.Access;

/// <summary>What the storage of the activity of the agents names an agent by (A6.10, A6.11): the SHA-256 of its reference, which tells neither its person nor its client.</summary>
internal static class AgentFingerprint
{
    internal static TokenFingerprint Of(PersonAgent agent) =>
        new(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(AgentReference.Of(agent).Text))));
}
