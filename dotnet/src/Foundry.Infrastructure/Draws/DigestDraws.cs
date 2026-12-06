using System.Buffers.Binary;
using System.Security.Cryptography;
using Foundry.Domain.Design;

namespace Foundry.Infrastructure.Draws;

/// <summary>
/// The draws of one key: the 32-bit words of its SHA-256 blocks, block after block. A bounded draw rejects the words above
/// the largest multiple of the bound, so that every value below the bound is as likely. Port of <c>DigestDraws.java</c>.
/// </summary>
internal sealed class DigestDraws : IDraws
{
    private const long Words = 1L << 32;

    private readonly byte[] key;
    private byte[] block = [];
    private int position;
    private long counter;

    internal DigestDraws(byte[] key)
    {
        this.key = (byte[])key.Clone();
    }

    public int Below(int bound)
    {
        if (bound <= 0)
        {
            throw new ArgumentException("A bound is positive: " + bound);
        }

        var accepted = Words - (Words % bound);
        var word = NextWord();
        while (word >= accepted)
        {
            word = NextWord();
        }

        return (int)(word % bound);
    }

    public long AnyLong()
    {
        var high = NextWord();
        var low = NextWord();
        return (high << 32) | low;
    }

    private long NextWord()
    {
        if (position >= block.Length)
        {
            block = Digest();
            position = 0;
            counter++;
        }

        var word = BinaryPrimitives.ReadUInt32BigEndian(block.AsSpan(position, sizeof(uint)));
        position += sizeof(uint);
        return word;
    }

    /// <summary>SHA-256 of the counter as eight big-endian bytes, then the key: the next block.</summary>
    private byte[] Digest()
    {
        var input = new byte[sizeof(long) + key.Length];
        BinaryPrimitives.WriteInt64BigEndian(input, counter);
        key.CopyTo(input, sizeof(long));
        return SHA256.HashData(input);
    }
}
