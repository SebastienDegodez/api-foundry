using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Whether a name observed in traffic reads as a value rather than as a name (§11 Données): a body keyed by emails,
/// ids or keys, a query that carries a token as its name. Such a name is never written in a document. It reads as a
/// value when it is an email, a UUID, a date, a number (<c>1042</c>, <c>C-1042</c>), an AWS access key, starts as a
/// known key or token does (<c>sk_live_</c>, <c>ghp_</c>, <c>eyJ</c>…), is a long run of hexadecimal digits, or a long
/// token of high entropy that changes between lower case, upper case and digits at most characters. A name of words and
/// versions (<c>x509</c>, <c>h264</c>, <c>fy2024</c>, <c>iso3166Alpha2CountryCode</c>) stays a name. Read character by
/// character, by Foundry's own rules: no pattern of a contract ever runs on it.
/// </summary>
internal static class ValueLikeName
{
    private const int AwsLength = 20;
    private const int NumberDigits = 4;
    private const int KeyLength = 12;
    private const int HexadecimalLength = 12;
    private const int UuidLength = 36;
    private const int TokenLength = 20;
    private const double TokenEntropy = 4.0;
    private const int TokenDigits = 3;
    private const string Hexadecimal = "0123456789abcdef";
    private const int Base36Length = 16;
    private const int Base36Digits = 4;
    private const int Base36LongestWord = 5;
    private const double Base36Entropy = 3.5;

    private static readonly string[] SecretPrefixes =
    [
        "sk_live_", "sk_test_", "rk_live_", "rk_test_", "pk_live_", "pk_test_", "ghp_", "gho_", "ghu_", "ghs_", "ghr_",
        "github_pat_", "xoxa-", "xoxb-", "xoxp-", "xoxr-", "xoxs-",
    ];

    private static readonly string[] KeyPrefixes = ["AIza", "eyJ"];
    private static readonly string[] AwsPrefixes = ["AKIA", "ASIA"];
    private static readonly IReadOnlyList<int> UuidDashes = Enumerable.Range(1, 4).Select(group => (group * 5) + 3).ToList();

    internal static bool Reads(string name) =>
        Email(name) || Uuid(name) || Date(name) || Number(name) || Secret(name) || Aws(name) || HexadecimalRun(name)
        || Token(name) || Base36(name);

    private static bool Email(string name)
    {
        var at = name.IndexOf('@', StringComparison.Ordinal);
        return at > 0 && name.IndexOf('.', at) > at + 1;
    }

    private static bool Uuid(string name)
    {
        var lower = PlainText.LowerCaseRoot(name);
        return name.Length == UuidLength && UuidDashes.All(index => lower[index] == '-')
            && lower.Where(character => character != '-').All(character => Hexadecimal.Contains(character, StringComparison.Ordinal));
    }

    /// <summary><c>2024-01-31</c>, at its start.</summary>
    private static bool Date(string name) =>
        name.Length >= 10 && Digits(name[..4]) && name[4] == '-' && Digits(name[5..7]) && name[7] == '-' && Digits(name[8..10]);

    private static bool Digits(string text) => text.All(Digit);

    private static bool Digit(char character) => character >= '0' && character <= '9';

    /// <summary>
    /// At least <see cref="NumberDigits"/> digits, more than half of its characters, and not a word followed by its
    /// digits: <c>1042</c>, <c>C-1042</c>, <c>INV-2024-001</c>, never <c>fy2024</c>.
    /// </summary>
    private static bool Number(string name)
    {
        long digits = name.Count(Digit);
        return digits >= NumberDigits && digits * 2 > name.Length && !WordThenDigits(name);
    }

    /// <summary>Two letters or more, then only digits: <c>fy2024</c>, <c>abc1234</c>.</summary>
    private static bool WordThenDigits(string name)
    {
        var letters = name.TakeWhile(char.IsLetter).Count();
        return letters >= 2 && Digits(name[letters..]);
    }

    /// <summary><c>AKIA</c> or <c>ASIA</c>, then 16 upper case letters or digits.</summary>
    private static bool Aws(string name) =>
        name.Length == AwsLength && AwsPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal))
        && name[AwsPrefixes[0].Length..].All(character => Digit(character) || (character >= 'A' && character <= 'Z'));

    private static bool Secret(string name)
    {
        var lower = PlainText.LowerCaseRoot(name);
        return SecretPrefixes.Any(prefix => lower.StartsWith(prefix, StringComparison.Ordinal))
            || (name.Length >= KeyLength && KeyPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)));
    }

    private static bool HexadecimalRun(string name)
    {
        var lower = PlainText.LowerCaseRoot(name);
        return name.Length >= HexadecimalLength
            && lower.All(character => Hexadecimal.Contains(character, StringComparison.Ordinal))
            && lower.Any(Digit);
    }

    /// <summary>
    /// At least <see cref="TokenLength"/> characters, <see cref="TokenDigits"/> digits, spread as a random key's, and
    /// changing between lower case, upper case and digits at half of its characters at least, where a camel case name
    /// changes only between its words.
    /// </summary>
    private static bool Token(string name) =>
        name.Length >= TokenLength && name.Count(Digit) >= TokenDigits
        && Entropy(name) >= TokenEntropy && Changes(name) * 2 >= name.Length;

    /// <summary>
    /// At least <see cref="Base36Length"/> lower case letters and digits, at least <see cref="Base36Digits"/> of them
    /// digits, no run of more than <see cref="Base36LongestWord"/> letters, spread as a random key's: a lower case key
    /// (<c>a8f3k2l9q0w7e5r1</c>) changes class too seldom to read as a token, while a name of words
    /// (<c>sha256withrsaencryption</c>) runs longer words.
    /// </summary>
    private static bool Base36(string name) =>
        name.Length >= Base36Length
        && name.All(character => Digit(character) || (character >= 'a' && character <= 'z'))
        && name.Count(Digit) >= Base36Digits
        && LongestWord(name) <= Base36LongestWord && Entropy(name) >= Base36Entropy;

    private static int LongestWord(string name)
    {
        var longest = 0;
        var run = 0;
        foreach (var character in name)
        {
            run = Digit(character) ? 0 : run + 1;
            longest = Math.Max(longest, run);
        }

        return longest;
    }

    /// <summary>How many times two characters in a row are of different classes.</summary>
    private static long Changes(string name) =>
        Enumerable.Range(1, Math.Max(0, name.Length - 1)).LongCount(index => Kind(name[index - 1]) != Kind(name[index]));

    /// <summary>Its class: 0 a digit, 1 a lower case letter, 2 an upper case one, 3 else.</summary>
    private static int Kind(char character)
    {
        if (Digit(character))
        {
            return 0;
        }

        if (char.IsLower(character) || OtherLowercase(character))
        {
            return 1;
        }

        return char.IsUpper(character) || OtherUppercase(character) ? 2 : 3;
    }

    /// <summary>
    /// Java's <c>Character.isLowerCase</c> also counts the Other_Lowercase property (<c>ª</c>, <c>º</c>, modifier letters,
    /// small roman numerals, circled small letters), which .NET's <c>char.IsLower</c> (category Ll) does not.
    /// </summary>
    private static bool OtherLowercase(char character) =>
        OtherLowercaseRanges().Any(range => character >= range[0] && character <= range[1]);

    /// <summary>Java's <c>Character.isUpperCase</c> also counts Other_Uppercase: roman numerals, circled capital letters.</summary>
    private static bool OtherUppercase(char character) =>
        character is (>= '\u2160' and <= '\u216F') or (>= '\u24B6' and <= '\u24CF');

    /// <summary>The Other_Lowercase ranges below U+10000, as Java 21 reads them; built at each read, never a static table.</summary>
    private static string[] OtherLowercaseRanges() =>
        "\u00AA\u00AA \u00BA\u00BA \u02B0\u02B8 \u02C0\u02C1 \u02E0\u02E4 \u0345\u0345 \u037A\u037A \u10FC\u10FC \u1D2C\u1D6A \u1D78\u1D78 \u1D9B\u1DBF \u2071\u2071 \u207F\u207F \u2090\u209C \u2170\u217F \u24D0\u24E9 \u2C7C\u2C7D \uA69C\uA69D \uA770\uA770 \uA7F8\uA7F9 \uAB5C\uAB5F"
            .Split(' ');

    /// <summary>
    /// Shannon entropy, in bits per character. Java sums the shares of a <c>HashMap</c> of counts, in the order of its
    /// buckets, with the compensated sum of <c>DoubleStream.sum</c>: both are kept, so that a name on the threshold
    /// reads the same.
    /// </summary>
    private static double Entropy(string name)
    {
        var counts = name.GroupBy(character => (int)character).ToList();
        var buckets = Buckets(counts.Count);
        return CompensatedSum(
            counts.OrderBy(count => count.Key & (buckets - 1)).Select(count => (double)count.Count() / name.Length)
                .Select(share => -share * Math.Log(share) / Math.Log(2)));
    }

    /// <summary>The size of the table of a Java <c>HashMap</c> of that many entries: 16, doubled past three quarters full.</summary>
    private static int Buckets(int entries) =>
        Enumerable.Range(4, 28).Select(power => 1 << power).First(size => entries <= size * 3 / 4);

    /// <summary>The Kahan sum of <c>DoubleStream.sum</c> (<c>Collectors.sumWithCompensation</c> and <c>computeFinalSum</c>).</summary>
    private static double CompensatedSum(IEnumerable<double> values)
    {
        var (sum, compensation) = values.Aggregate(
            (Sum: 0.0, Compensation: 0.0),
            (total, value) =>
            {
                var corrected = value - total.Compensation;
                var next = total.Sum + corrected;
                return (next, next - total.Sum - corrected);
            });
        return sum - compensation;
    }
}
