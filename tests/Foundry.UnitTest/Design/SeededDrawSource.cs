using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// A test source of draws: SplitMix64 started from a 64-bit FNV-1a hash of the key's text. Deterministic and well
/// spread, so that the properties of the generators hold over many seeds; the production source lives in the
/// infrastructure. Port of SeededDrawSource.java.
/// </summary>
public sealed class SeededDrawSource : IDrawSource
{
    public IDraws DrawsFor(DrawKey key) => new Sequence(Hash(key.Text()));

    private static ulong Hash(string text)
    {
        var hash = 0xcbf29ce484222325UL;
        foreach (var character in text)
        {
            hash = unchecked((hash ^ character) * 0x100000001b3UL);
        }
        return hash;
    }

    private sealed class Sequence : IDraws
    {
        private ulong state;

        internal Sequence(ulong state)
        {
            this.state = state;
        }

        public int Below(int bound)
        {
            var remainder = AnyLong() % bound;
            return (int)(remainder < 0 ? remainder + bound : remainder);
        }

        public long AnyLong()
        {
            unchecked
            {
                state += 0x9e3779b97f4a7c15UL;
                var mixed = (state ^ (state >> 30)) * 0xbf58476d1ce4e5b9UL;
                mixed = (mixed ^ (mixed >> 27)) * 0x94d049bb133111ebUL;
                return (long)(mixed ^ (mixed >> 31));
            }
        }
    }
}
