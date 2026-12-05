using System.Text;

namespace Foundry.Domain.Design;

/// <summary>
/// The anchored regular expression of a <see cref="StepPattern"/> matched as <c>java.util.regex</c> (JDK 21) matches
/// it with <c>matches()</c>: the same nodes (<c>Slice</c>, <c>CharProperty</c>, <c>Ques</c>, lazy <c>Curly</c>,
/// <c>CharPropertyGreedy</c>, <c>GroupHead</c>, <c>GroupTail</c>, <c>LastNode</c>) in the same order, every character
/// read through <see cref="IStepText.CharAt"/>, so that the captures, the reads and the abandon of a
/// <see cref="BoundedText"/> are those of Java. Its closed grammar: quoted literals, <c>(.+?)</c>, <c>(.*)</c>,
/// <c>(-?\d+)</c>, <c>(-?\d*\.?\d+)</c>, <c>(\S+)</c> and <c>"([^"]*)"</c>.
/// </summary>
internal sealed class StepMatcher
{
    private readonly IStepText text;

    /// <summary>The start and end of each group, by pairs (group 0 unused), then the start each group head saw.</summary>
    private readonly int[] positions;

    private StepMatcher(IStepText text, int groups)
    {
        this.text = text;
        positions = Enumerable.Repeat(-1, (groups + 1) * 3).ToArray();
    }

    /// <summary>The nodes of a step expression; literals are merged as Java's parser merges them into one slice.</summary>
    internal sealed class Expression
    {
        private readonly List<Node> nodes = [];
        private readonly StringBuilder literal = new();

        internal int Groups => nodes.OfType<GroupHead>().Count();

        /// <summary>The literal text, as <c>Pattern.quote</c> writes it.</summary>
        internal Expression Quoted(string quoted)
        {
            literal.Append(quoted);
            return this;
        }

        /// <summary>The regular expression of a parameter type, or <c>(.+?)</c> when the name is no type.</summary>
        internal Expression Parameter(string type)
        {
            var quotedString = type == "string";
            Quoted(quotedString ? "\"" : "");
            Flush();
            var group = Groups + 1;
            nodes.Add(new GroupHead(group));
            nodes.AddRange(Inner(type));
            nodes.Add(new GroupTail(group));
            return Quoted(quotedString ? "\"" : "");
        }

        /// <summary>The first node, the nodes linked in order and ended by the full-match check.</summary>
        internal Node Compiled()
        {
            Flush();
            Node next = new LastNode();
            Enumerable.Range(0, nodes.Count).Reverse().ToList().ForEach(index => next = nodes[index].Before(next));
            return next;
        }

        private static IEnumerable<Node> Inner(string type) => type switch
        {
            "" => [new Greedy(Dot, 0)],
            "int" => [new Ques(new Atom(Single('-'), true)), new BmpGreedy(Digit, 1)],
            "float" => [new Ques(new Atom(Single('-'), true)), new BmpGreedy(Digit, 0), new Ques(new Atom(Single('.'), true)), new BmpGreedy(Digit, 1)],
            "word" => [new Greedy(NotSpace, 1)],
            "string" => [new Greedy(NotQuote, 0)],
            _ => [new Lazy(new Atom(Dot, false), 1)],
        };

        private void Flush()
        {
            var codePoints = CodePoints(literal.ToString()).ToArray();
            literal.Clear();
            nodes.AddRange(codePoints.Length == 0 ? [] : [new Slice(codePoints)]);
        }

        private static IEnumerable<int> CodePoints(string written)
        {
            for (var index = 0; index < written.Length; index += Width(CodePoint(written, index)))
            {
                yield return CodePoint(written, index);
            }
        }

        private static int CodePoint(string written, int index) =>
            char.IsHighSurrogate(written[index]) && index + 1 < written.Length && char.IsLowSurrogate(written[index + 1])
                ? char.ConvertToUtf32(written[index], written[index + 1])
                : written[index];
    }

    /// <summary>The group spans if the whole text matches, group 1 first; null when it does not.</summary>
    internal static (int Start, int End)[]? Matches(Node root, int groups, IStepText text)
    {
        var matcher = new StepMatcher(text, groups);
        return root.Match(matcher, 0)
            ? Enumerable.Range(1, groups).Select(group => (matcher.positions[group * 2], matcher.positions[(group * 2) + 1])).ToArray()
            : null;
    }

    // Java's CharPredicates: `.` without DOTALL, ASCII `\d` and `\S`, the class `[^"]`.
    private static bool Dot(int character) =>
        character != '\n' && character != '\r' && (character | 1) != '\u2029' && character != '\u0085';

    private static bool Digit(int character) => character is >= '0' and <= '9';

    private static bool NotSpace(int character) => character is not (' ' or '\t' or '\n' or '\u000B' or '\f' or '\r');

    private static bool NotQuote(int character) => character != '"';

    private static Func<int, bool> Single(char expected) => character => character == expected;

    private static int Width(int codePoint) => codePoint >= 0x10000 ? 2 : 1;

    /// <summary><c>Character.codePointAt(CharSequence, int)</c>: one read, two for a surrogate pair.</summary>
    private int CodePointAt(int index)
    {
        var high = text.CharAt(index);
        return char.IsHighSurrogate(high) && index + 1 < text.Length ? After(high, text.CharAt(index + 1)) : high;
    }

    /// <summary><c>Character.codePointBefore(CharSequence, int)</c>: one read, two for a surrogate pair.</summary>
    private int CodePointBefore(int index)
    {
        var low = text.CharAt(index - 1);
        return char.IsLowSurrogate(low) && index - 1 > 0 ? Before(text.CharAt(index - 2), low) : low;
    }

    private static int After(char high, char low) => char.IsLowSurrogate(low) ? char.ConvertToUtf32(high, low) : high;

    private static int Before(char high, char low) => char.IsHighSurrogate(high) ? char.ConvertToUtf32(high, low) : low;

    /// <summary>A node of the compiled expression: it matches from an index and asks the next one for the rest.</summary>
    internal abstract class Node
    {
        protected Node Next { get; private set; } = null!;

        internal Node Before(Node next)
        {
            Next = next;
            return this;
        }

        internal abstract bool Match(StepMatcher matcher, int index);
    }

    /// <summary><c>LastNode</c> under <c>matches()</c>: the whole text is read.</summary>
    private sealed class LastNode : Node
    {
        internal override bool Match(StepMatcher matcher, int index) => index == matcher.text.Length;
    }

    /// <summary>
    /// <c>Slice</c> (or a lone <c>BmpCharProperty</c>) for a literal of the basic plane, <c>SliceS</c> (or a lone
    /// <c>CharProperty</c>) for one that holds a supplementary character; the reads are the same either way.
    /// </summary>
    private sealed class Slice(int[] buffer) : Node
    {
        private readonly bool supplementary = buffer.Any(codePoint => codePoint >= 0x10000);

        internal override bool Match(StepMatcher matcher, int index)
        {
            var end = index;
            for (var position = 0; position < buffer.Length && end >= 0; position++)
            {
                end = Read(matcher, end, buffer[position]);
            }

            return end >= 0 && Next.Match(matcher, end);
        }

        private int Read(StepMatcher matcher, int at, int expected) =>
            supplementary ? ReadCodePoint(matcher, at, expected) : ReadCharacter(matcher, at, expected);

        private static int ReadCharacter(StepMatcher matcher, int at, int expected) =>
            at < matcher.text.Length && expected == matcher.text.CharAt(at) ? at + 1 : -1;

        private static int ReadCodePoint(StepMatcher matcher, int at, int expected)
        {
            var read = at < matcher.text.Length ? matcher.CodePointAt(at) : -1;
            return read == expected && at + Width(read) <= matcher.text.Length ? at + Width(read) : -1;
        }
    }

    /// <summary>A single character property matched once, as a quantifier's atom: the index after it, or -1.</summary>
    private sealed class Atom(Func<int, bool> predicate, bool basicPlane)
    {
        internal int Match(StepMatcher matcher, int index) =>
            index >= matcher.text.Length ? -1
            : basicPlane ? (predicate(matcher.text.CharAt(index)) ? index + 1 : -1)
            : CodePoint(matcher, index);

        /// <summary><c>CharProperty.match</c>: the code point, its width within the text, then the predicate.</summary>
        private int CodePoint(StepMatcher matcher, int index)
        {
            var read = matcher.CodePointAt(index);
            var after = index + Width(read);
            return after <= matcher.text.Length && predicate(read) ? after : -1;
        }
    }

    /// <summary>Greedy <c>Ques</c>: the atom then the rest, else the rest alone.</summary>
    private sealed class Ques(Atom atom) : Node
    {
        internal override bool Match(StepMatcher matcher, int index)
        {
            var last = atom.Match(matcher, index);
            return (last >= 0 && Next.Match(matcher, last)) || Next.Match(matcher, index);
        }
    }

    /// <summary>
    /// Lazy <c>Curly</c> (<c>match</c> then <c>match1</c>): the minimum, then the rest tried before each further atom.
    /// Its maximum, <c>MAX_REPS</c>, is never reached by a text that fits a string.
    /// </summary>
    private sealed class Lazy(Atom atom, int minimum) : Node
    {
        internal override bool Match(StepMatcher matcher, int index)
        {
            var at = index;
            for (var count = 0; count < minimum && at >= 0; count++)
            {
                at = atom.Match(matcher, at);
            }

            while (at >= 0 && !Next.Match(matcher, at))
            {
                at = Further(matcher, at);
            }

            return at >= 0;
        }

        /// <summary>One more atom, -1 when it fails or does not move forward.</summary>
        private int Further(StepMatcher matcher, int at)
        {
            var last = atom.Match(matcher, at);
            return last == at ? -1 : last;
        }
    }

    /// <summary><c>CharPropertyGreedy</c>: as many code points as match, then backs off one code point at a time.</summary>
    private sealed class Greedy(Func<int, bool> predicate, int minimum) : Node
    {
        internal override bool Match(StepMatcher matcher, int index)
        {
            var at = index;
            var count = 0;
            var step = 0;
            while (at < matcher.text.Length && (step = Forward(matcher, at)) >= 0)
            {
                at = step;
                count++;
            }

            var matched = false;
            while (count >= minimum && !(matched = Next.Match(matcher, at)) && count > minimum)
            {
                at = Math.Max(index, at - Width(matcher.CodePointBefore(at)));
                count--;
            }

            return matched;
        }

        /// <summary>
        /// The index after the code point if it matches, else -1. Java reads the high half again when the region cuts a
        /// surrogate pair; the region here is always the whole text, so that never happens.
        /// </summary>
        private int Forward(StepMatcher matcher, int at)
        {
            var read = matcher.CodePointAt(at);
            return predicate(read) ? at + Width(read) : -1;
        }
    }

    /// <summary><c>BmpCharPropertyGreedy</c>: as many characters as match, then backs off without reading.</summary>
    private sealed class BmpGreedy(Func<int, bool> predicate, int minimum) : Node
    {
        internal override bool Match(StepMatcher matcher, int index)
        {
            var at = index;
            var count = 0;
            while (at < matcher.text.Length && predicate(matcher.text.CharAt(at)))
            {
                at++;
                count++;
            }

            var matched = false;
            while (count >= minimum && !(matched = Next.Match(matcher, at)))
            {
                at--;
                count--;
            }

            return matched;
        }
    }

    /// <summary><c>GroupHead</c>: keeps where the group starts while the rest is tried.</summary>
    private sealed class GroupHead(int group) : Node
    {
        internal override bool Match(StepMatcher matcher, int index)
        {
            var local = Local(matcher, group);
            var saved = matcher.positions[local];
            matcher.positions[local] = index;
            var matched = Next.Match(matcher, index);
            matcher.positions[local] = saved;
            return matched;
        }

        internal static int Local(StepMatcher matcher, int group) => (matcher.positions.Length / 3 * 2) + group;
    }

    /// <summary><c>GroupTail</c>: sets the group's span, and unsets it if the rest fails.</summary>
    private sealed class GroupTail(int group) : Node
    {
        internal override bool Match(StepMatcher matcher, int index)
        {
            var start = matcher.positions[group * 2];
            var end = matcher.positions[(group * 2) + 1];
            matcher.positions[group * 2] = matcher.positions[GroupHead.Local(matcher, group)];
            matcher.positions[(group * 2) + 1] = index;
            if (Next.Match(matcher, index))
            {
                return true;
            }

            matcher.positions[group * 2] = start;
            matcher.positions[(group * 2) + 1] = end;
            return false;
        }
    }
}
