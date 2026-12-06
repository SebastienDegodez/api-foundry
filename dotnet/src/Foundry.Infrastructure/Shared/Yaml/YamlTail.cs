using System.Text;

namespace Foundry.Infrastructure.Shared.Yaml;

/// <summary>
/// What SnakeYAML's <c>ScannerImpl.scanToNextToken</c> reads past the prefix <see cref="JacksonYaml"/> parsed, when the
/// first document needs the token that follows its last one and only blanks and comments lie before the cut: spaces,
/// comments (from <c>#</c> to the line break) and line breaks skipped (outside a flow collection, a tab is a token), the
/// rest of the stream decoded as Jackson's <c>UTF8Reader</c> does and checked printable as SnakeYAML's
/// <c>StreamReader</c> does, by blocks, never whole. The token found, the chunk of 1 023 characters that holds its first
/// four characters is checked too, as SnakeYAML reads it.
/// </summary>
internal sealed class YamlTail
{
    private const int Block = 64 * 1024;

    private readonly Stream stream;
    private readonly StringBuilder characters = new();
    private readonly byte[] bytes = new byte[Block];
    private int start;
    private int end;
    private bool streamEnded;
    private bool decodingStopped;

    /// <summary>The index in the stream of the first character still held.</summary>
    private long offset;

    /// <summary>The next character to scan, in <see cref="characters"/>.</summary>
    private int position;

    /// <summary>The characters already checked printable, in <see cref="characters"/>.</summary>
    private int checkedCharacters;

    /// <summary>The index in the stream of the first character refused (not UTF-8, not printable), once decoded.</summary>
    private long? problem;

    private int column;

    /// <summary>What follows the first document's last token.</summary>
    public enum Next
    {
        /// <summary>The end of the stream.</summary>
        End,

        /// <summary><c>---</c> or <c>...</c> at the start of a line, followed by a blank.</summary>
        DocumentMarker,

        /// <summary>Any other token.</summary>
        Token,
    }

    /// <param name="text">The characters of the prefix, checked already.</param>
    /// <param name="from">Where in them SnakeYAML goes on reading.</param>
    /// <param name="carried">The bytes of the prefix left undecoded, a sequence its cut divides.</param>
    /// <param name="stream">The rest of the stream.</param>
    public YamlTail(string text, int from, ReadOnlySpan<byte> carried, Stream stream)
    {
        this.stream = stream;
        characters.Append(text, from, text.Length - from);
        offset = from;
        checkedCharacters = characters.Length;
        column = from == 0 || IsLineBreak(text[from - 1]) ? 0 : 1;
        carried.CopyTo(bytes);
        end = carried.Length;
    }

    /// <summary>The next token, after the blanks and comments; refused with <see cref="IOException"/> on a refused character read.</summary>
    public Next NextToken()
    {
        while (true)
        {
            while (Peek(0) == ' ')
            {
                Forward();
            }

            if (Peek(0) == '#')
            {
                while (!AtEnd() && !IsLineBreak(Peek(0)))
                {
                    Forward();
                }
            }

            if (!LineBreak())
            {
                break;
            }
        }

        if (AtEnd())
        {
            return Next.End;
        }

        var marker = column == 0 && Peek(1) == Peek(0) && Peek(2) == Peek(0) && Peek(0) is '-' or '.'
            && (Peek(3) is '\0' or ' ' or '\t' || IsLineBreak(Peek(3)));
        CheckChunkOf(offset + position + 3);
        return marker ? Next.DocumentMarker : Next.Token;
    }

    private static bool IsLineBreak(char c) => c is '\r' or '\n' or '\u0085' or '\u2028' or '\u2029';

    /// <summary>SnakeYAML's <c>scanLineBreak</c>: <c>\r\n</c> is one line break.</summary>
    private bool LineBreak()
    {
        if (!IsLineBreak(Peek(0)))
        {
            return false;
        }

        if (Peek(0) == '\r' && Peek(1) == '\n')
        {
            Forward();
        }

        Forward();
        column = 0;
        return true;
    }

    private bool AtEnd() => Peek(0) == '\0' && position >= characters.Length;

    private void Forward()
    {
        position++;
        column++;
        if (position >= Block)
        {
            characters.Remove(0, position);
            offset += position;
            checkedCharacters -= position;
            position = 0;
        }
    }

    /// <summary>The character <paramref name="ahead"/> of the next one, <c>\0</c> past the end of the stream as SnakeYAML gives.</summary>
    private char Peek(int ahead)
    {
        while (position + ahead >= checkedCharacters && Decode())
        {
        }

        if (position + ahead < checkedCharacters)
        {
            return characters[position + ahead];
        }

        return problem is null ? '\0' : throw Refused();
    }

    /// <summary>The chunk that holds this character read, as SnakeYAML reads it: refused if it holds a refused character.</summary>
    private void CheckChunkOf(long index)
    {
        var chunkEnd = ((index / JacksonYaml.ReadChunk) + 1) * JacksonYaml.ReadChunk;
        while (offset + checkedCharacters < chunkEnd && Decode())
        {
        }

        if (problem < chunkEnd)
        {
            throw Refused();
        }
    }

    private static IOException Refused() => new("Not UTF-8 text, or a character YAML does not allow");

    /// <summary>One more block of the stream decoded and checked; false when there is nothing more to decode.</summary>
    private bool Decode()
    {
        if (decodingStopped)
        {
            return false;
        }

        var checkedBefore = checkedCharacters;
        Fill();
        while (start < end && !(Cutting() && !streamEnded))
        {
            if (!JacksonYaml.Next(bytes.AsSpan(0, end), ref start, characters))
            {
                Stop(characters.Length);
                break;
            }
        }

        if (start >= end && streamEnded)
        {
            decodingStopped = true;
        }

        // A high surrogate at the end waits for its low one, unless nothing more comes.
        var checkable = !decodingStopped && characters.Length > 0 && char.IsHighSurrogate(characters[^1])
            ? characters.Length - 1
            : characters.Length;
        if (JacksonYaml.FirstNotPrintable(characters, checkable, checkedCharacters) is { } refused)
        {
            Stop(refused);
            checkedCharacters = refused;
        }
        else
        {
            checkedCharacters = checkable;
        }

        return !decodingStopped || checkedCharacters > checkedBefore;
    }

    private bool Cutting() => JacksonYaml.Cut(bytes.AsSpan(start, end - start));

    private void Stop(int at)
    {
        problem = Math.Min(problem ?? long.MaxValue, offset + at);
        characters.Length = Math.Min(characters.Length, at);
        decodingStopped = true;
    }

    /// <summary>More bytes from the stream, the undecoded ones moved first.</summary>
    private void Fill()
    {
        if (streamEnded || end - start > 4)
        {
            return;
        }

        bytes.AsSpan(start, end - start).CopyTo(bytes);
        end -= start;
        start = 0;
        var read = stream.Read(bytes, end, bytes.Length - end);
        streamEnded = read == 0;
        end += read;
    }
}
