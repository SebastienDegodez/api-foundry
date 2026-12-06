using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Draws;

namespace Foundry.UnitTest.DesignAdapters;

/// <summary>The production source of draws (§11 Reproductibilité): deterministic per key, in range, and each key its own sequence.</summary>
public sealed class DigestDrawSourceTests
{
    private static readonly DrawKey Key = new(new Seed("4211"), "generators.format v1\nPOST /orders\niban");
    private readonly DigestDrawSource source = new();

    [Fact]
    public void TheSameKeyGivesTheSameDrawsAndAnotherKeyOthers()
    {
        Assert.Equal(Longs(Key), Longs(Key));
        Assert.NotEqual(Longs(Key), Longs(Key with { Seed = new Seed("4212") }));
        Assert.NotEqual(Longs(Key), Longs(Key with { Subject = "generators.format v1\nPOST /refunds\niban" }));
    }

    [Fact]
    public void TheDrawsAreTheWordsOfTheKeysSha256BlocksInCounterMode()
    {
        var draws = source.DrawsFor(Key);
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
        // About 30 % of the words are above 2 × 1 500 000 000 and must be rejected.
        const int bound = 1_500_000_000;
        for (var seed = 0; seed < 50; seed++)
        {
            var key = new DrawKey(new Seed(seed.ToString(System.Globalization.CultureInfo.InvariantCulture)), "subject");
            var expected = Words(key, 3).First(word => word < 2L * bound) % bound;

            Assert.Equal(expected, source.DrawsFor(key).Below(bound));
        }
    }

    [Fact]
    public void EveryValueBelowTheBoundIsDrawnAndNoneBeyond()
    {
        var draws = source.DrawsFor(Key);

        var drawn = Enumerable.Range(0, 1000).Select(_ => draws.Below(7)).ToHashSet();

        Assert.Equal([0, 1, 2, 3, 4, 5, 6], drawn.Order());
        Assert.Equal(0, source.DrawsFor(Key).Below(1));
    }

    [Fact]
    public void OneOfPicksEveryChoice()
    {
        var draws = source.DrawsFor(Key);

        var picked = Enumerable.Range(0, 100).Select(_ => draws.OneOf(["a", "b", "c"])).ToHashSet();

        Assert.Equal(["a", "b", "c"], picked.Order());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void ABoundIsPositive(int bound)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => source.DrawsFor(Key).Below(bound));
        Assert.InRange(source.DrawsFor(Key).Below(int.MaxValue), 0, int.MaxValue);
    }

    [Fact]
    public void TheKeyIsCopied()
    {
        var key = Encoding.UTF8.GetBytes(Key.Text());
        var draws = new DigestDraws(key);
        key[0] = (byte)'x';

        var words = Words(Key, 1);
        Assert.Equal((words[0] << 32) | words[1], draws.AnyLong());
    }

    private List<long> Longs(DrawKey key)
    {
        var draws = source.DrawsFor(key);
        return [.. Enumerable.Range(0, 4).Select(_ => draws.AnyLong())];
    }

    /// <summary>The unsigned 32-bit words of SHA-256(counter as 8 bytes, key text), block after block: the definition, written apart from the adapter.</summary>
    private static List<long> Words(DrawKey key, int blocks) =>
    [
        .. Enumerable.Range(0, blocks)
            .Select(counter => SHA256.HashData([.. BitConverter.GetBytes((long)counter).Reverse(), .. Encoding.UTF8.GetBytes(key.Text())]))
            .SelectMany(block => Enumerable.Range(0, 8).Select(index => (long)BinaryPrimitives.ReadUInt32BigEndian(block.AsSpan(4 * index, 4)))),
    ];
}
