using System.Security.Cryptography;
using System.Text;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>Who gives an idempotency key, and the team space they work in: the same key given by someone else, or in another space, is another one.</summary>
public sealed record KeyHolder(PersonId Person, TeamSpaceId? Space);

/// <summary>What names a call that can be asked again: a text of a fixed length, which tells neither the person nor their key.</summary>
public sealed record RepeatableCallId(string Value)
{
    /// <summary>The call this holder names with this key.</summary>
    public static RepeatableCallId Of(KeyHolder holder, IdempotencyKey key)
    {
        ArgumentNullException.ThrowIfNull(holder);
        ArgumentNullException.ThrowIfNull(key);
        var space = holder.Space?.Value ?? string.Empty;
        return new(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{holder.Person.Key}:{space.Length}:{space}{key.Value}"))));
    }
}
