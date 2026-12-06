using System.Text;
using Foundry.Domain.Design;

namespace Foundry.Infrastructure.Draws;

/// <summary>
/// The production <see cref="IDrawSource"/>: SHA-256 in counter mode over the key's text. Block <c>n</c> of a key is
/// <c>SHA-256(n as 8 bytes, key text in UTF-8)</c>; the draws read its words in order. The same key always gives the same
/// draws (§11 Reproductibilité), on every platform, and nothing is drawn from <c>System.Random</c>. Port of
/// <c>DigestDrawSource.java</c>.
/// </summary>
public sealed class DigestDrawSource : IDrawSource
{
    public IDraws DrawsFor(DrawKey key) => new DigestDraws(Encoding.UTF8.GetBytes(key.Text()));
}
