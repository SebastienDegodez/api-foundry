using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Draws;

namespace Foundry.UnitTest.Draws;

/// <summary>
/// The production source of draws (§11 Reproductibilité): SHA-256 in counter mode, checked against the definition written
/// apart from the adapter. Port of <c>DigestDrawSourceTest</c>.
/// </summary>
public sealed class DigestDrawSourceTests
{
    private static readonly DrawKey Key = new(new Seed("4211"), "generators.format v1\nPOST /orders\niban");
    private static readonly DigestDrawSource Source = new();

    [Fact]
    public void TheDrawsAreTheWordsOfTheKeysSha256BlocksInCounterMode()
    {
        var draws = Source.DrawsFor(Key);
        var words = Words(Key, 3);

        // Twelve longs read the twenty-four words of three blocks, across their edges.
        for (var index = 0; index < 12; index++)
        {
            Assert.Equal((words[2 * index] << 32) | words[(2 * index) + 1], draws.AnyLong());
        }
    }

    [Fact]
    public void ABoundedDrawIsTheFirstWordBelowTheLargestMultipleOfTheBound()
    {
        // About 30 % of the words are above 2 x 1 500 000 000 and must be rejected.
        const int bound = 1_500_000_000;
        const long accepted = 2L * bound;
        for (var seed = 0; seed < 50; seed++)
        {
            var key = new DrawKey(new Seed(seed.ToString(System.Globalization.CultureInfo.InvariantCulture)), "subject");
            var expected = Words(key, 3).First(word => word < accepted) % bound;

            Assert.Equal(expected, Source.DrawsFor(key).Below(bound));
        }
    }

    [Fact]
    public void ASmallBoundTakesTheWordModuloTheBound()
    {
        var draws = Source.DrawsFor(Key);
        var words = Words(Key, 1);

        for (var index = 0; index < 8; index++)
        {
            Assert.Equal(words[index] % 10, draws.Below(10));
        }
    }

    [Fact]
    public void TheSameKeyGivesTheSameDrawsAndAnotherKeyOthers()
    {
        var otherSeed = new DrawKey(new Seed("4212"), Key.Subject);
        var otherSubject = new DrawKey(Key.Seed, "generators.format v1\nPOST /refunds\niban");

        Assert.Equal(Longs(Key), Longs(Key));
        Assert.NotEqual(Longs(Key), Longs(otherSeed));
        Assert.NotEqual(Longs(Key), Longs(otherSubject));
    }

    [Fact]
    public void EveryValueBelowTheBoundIsDrawn()
    {
        var draws = Source.DrawsFor(Key);
        var drawn = new HashSet<int>();

        for (var index = 0; index < 1000; index++)
        {
            drawn.Add(draws.Below(7));
        }

        Assert.Equal(new HashSet<int> { 0, 1, 2, 3, 4, 5, 6 }, drawn);
        Assert.Equal(0, Source.DrawsFor(Key).Below(1));
    }

    [Fact]
    public void OneOfPicksEveryChoice()
    {
        var draws = Source.DrawsFor(Key);
        var picked = new HashSet<string>();

        for (var index = 0; index < 100; index++)
        {
            picked.Add(draws.OneOf(["a", "b", "c"]));
        }

        Assert.Equal(new HashSet<string> { "a", "b", "c" }, picked);
    }

    [Fact]
    public void ABoundIsPositive()
    {
        var draws = Source.DrawsFor(Key);

        Assert.Throws<ArgumentException>(() => draws.Below(0));
        Assert.Throws<ArgumentException>(() => draws.Below(-3));
        Assert.True(draws.Below(int.MaxValue) >= 0);
    }

    [Fact]
    public void TheKeyIsCopied()
    {
        var key = Encoding.UTF8.GetBytes(Key.Text());
        var draws = new DigestDraws(key);
        key[0] = (byte)'x';

        Assert.Equal((Words(Key, 1)[0] << 32) | Words(Key, 1)[1], draws.AnyLong());
    }

    private static List<long> Longs(DrawKey key)
    {
        var draws = Source.DrawsFor(key);
        return [.. Enumerable.Range(0, 4).Select(_ => draws.AnyLong())];
    }

    /// <summary>The unsigned 32-bit words of SHA-256(counter as 8 bytes, key text), block after block.</summary>
    private static List<long> Words(DrawKey key, int blocks)
    {
        var words = new List<long>();
        var text = Encoding.UTF8.GetBytes(key.Text());
        for (long counter = 0; counter < blocks; counter++)
        {
            var input = new byte[8 + text.Length];
            BinaryPrimitives.WriteInt64BigEndian(input, counter);
            text.CopyTo(input, 8);
            var digest = SHA256.HashData(input);
            for (var offset = 0; offset < digest.Length; offset += 4)
            {
                words.Add(BinaryPrimitives.ReadUInt32BigEndian(digest.AsSpan(offset, 4)));
            }
        }

        return words;
    }
}
