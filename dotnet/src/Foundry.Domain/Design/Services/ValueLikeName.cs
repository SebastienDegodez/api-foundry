using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Whether a name observed in traffic reads as a value rather than as a name (§11 Données): a body keyed by emails, ids
/// or keys, a query that carries a token as its name. Such a name is never written in a document. It reads as a value
/// when it is an email, a UUID, a date, a number (<c>1042</c>, <c>C-1042</c>), an AWS access key, starts as a known key
/// or token does (<c>sk_live_</c>, <c>ghp_</c>, <c>eyJ</c>…), is a long run of hexadecimal digits, or a long token of
/// high entropy that changes between lower case, upper case and digits at most characters. A name of words and versions
/// (<c>x509</c>, <c>h264</c>, <c>fy2024</c>, <c>iso3166Alpha2CountryCode</c>) stays a name. Read character by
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

    internal static bool Reads(string name) =>
        Email(name) || Uuid(name) || Date(name) || Number(name) || Secret(name) || Aws(name) || HexadecimalRun(name)
        || Token(name) || Base36(name);

    private static bool Email(string name)
    {
        int at = name.IndexOf('@', StringComparison.Ordinal);
        return at > 0 && name.IndexOf('.', at) > at + 1;
    }

    private static bool Uuid(string name)
    {
        string lower = PlainText.LowerCaseRoot(name);
        return name.Length == UuidLength && Enumerable.Range(0, UuidLength).Where(IsUuidDash).All(index => lower[index] == '-')
            && lower.Where(character => character != '-').All(character => Hexadecimal.Contains(character, StringComparison.Ordinal));
    }

    /// <summary>The places of the dashes of a UUID; a pattern, since a constant array lands in a nested compiler type.</summary>
    private static bool IsUuidDash(int index) => index is 8 or 13 or 18 or 23;

    /// <summary><c>2024-01-31</c>, at its start.</summary>
    private static bool Date(string name) =>
        name.Length >= 10 && Digits(name[..4]) && name[4] == '-' && Digits(name[5..7]) && name[7] == '-' && Digits(name[8..10]);

    private static bool Digits(string text) => text.All(Digit);

    private static bool Digit(char character) => character is >= '0' and <= '9';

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
        int letters = name.TakeWhile(char.IsLetter).Count();
        return letters >= 2 && Digits(name[letters..]);
    }

    /// <summary><c>AKIA</c> or <c>ASIA</c>, then 16 upper case letters or digits.</summary>
    private static bool Aws(string name) =>
        name.Length == AwsLength && AwsPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal))
        && name[AwsPrefixes[0].Length..].All(character => Digit(character) || character is >= 'A' and <= 'Z');

    private static bool Secret(string name)
    {
        string lower = PlainText.LowerCaseRoot(name);
        return SecretPrefixes.Any(prefix => lower.StartsWith(prefix, StringComparison.Ordinal))
            || (name.Length >= KeyLength && KeyPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)));
    }

    private static bool HexadecimalRun(string name)
    {
        string lower = PlainText.LowerCaseRoot(name);
        return name.Length >= HexadecimalLength
            && lower.All(character => Hexadecimal.Contains(character, StringComparison.Ordinal)) && lower.Any(Digit);
    }

    /// <summary>
    /// At least <see cref="TokenLength"/> characters, <see cref="TokenDigits"/> digits, spread as a random key's, and
    /// changing between lower case, upper case and digits at half of its characters at least, where a camel case name
    /// changes only between its words.
    /// </summary>
    private static bool Token(string name) =>
        name.Length >= TokenLength && name.Count(Digit) >= TokenDigits && Entropy(name) >= TokenEntropy
        && Changes(name) * 2 >= name.Length;

    /// <summary>
    /// At least <see cref="Base36Length"/> lower case letters and digits, at least <see cref="Base36Digits"/> of them
    /// digits, no run of more than <see cref="Base36LongestWord"/> letters, spread as a random key's: a lower case key
    /// (<c>a8f3k2l9q0w7e5r1</c>) changes class too seldom to read as a token, while a name of words
    /// (<c>sha256withrsaencryption</c>) runs longer words.
    /// </summary>
    private static bool Base36(string name) =>
        name.Length >= Base36Length && name.All(character => Digit(character) || character is >= 'a' and <= 'z')
        && name.Count(Digit) >= Base36Digits && LongestWord(name) <= Base36LongestWord && Entropy(name) >= Base36Entropy;

    private static int LongestWord(string name)
    {
        int longest = 0;
        int run = 0;
        foreach (char character in name)
        {
            run = Digit(character) ? 0 : run + 1;
            longest = Math.Max(longest, run);
        }

        return longest;
    }

    /// <summary>How many times two characters in a row are of different classes.</summary>
    private static long Changes(string name) =>
        Enumerable.Range(1, Math.Max(name.Length - 1, 0)).Count(index => Kind(name[index - 1]) != Kind(name[index]));

    /// <summary>Its class: 0 a digit, 1 a lower case letter, 2 an upper case one, 3 else.</summary>
    private static int Kind(char character)
    {
        if (Digit(character))
        {
            return 0;
        }

        if (JavaCharacters.IsLowerCase(character))
        {
            return 1;
        }

        return JavaCharacters.IsUpperCase(character) ? 2 : 3;
    }

    /// <summary>
    /// Shannon entropy, in bits per character, summed as Java sums it: over a <c>HashMap</c> of the counts, so in the
    /// order of its buckets, with <c>DoubleStream.sum</c>'s compensated summation. The bucket order is reimplemented
    /// without Java's treeify resize (it needs at least nine non-ASCII characters in one bucket); that could only change
    /// the order of the summands, hence the floating sum by rounding.
    /// </summary>
    private static double Entropy(string name)
    {
        var counts = name.GroupBy(character => character).Select(group => (Key: group.Key, Count: group.Count())).ToList();
        int capacity = 16;
        while (counts.Count > capacity * 3 / 4)
        {
            capacity *= 2;
        }

        var shares = counts.Select((entry, rank) => (entry.Key, entry.Count, Rank: rank))
            .OrderBy(entry => entry.Key & (capacity - 1)).ThenBy(entry => entry.Rank)
            .Select(entry => (double)entry.Count / name.Length)
            .Select(share => -share * Math.Log(share) / Math.Log(2));
        return CompensatedSum(shares);
    }

    /// <summary>The JDK 21 <c>Collectors.sumWithCompensation</c> and <c>computeFinalSum</c>.</summary>
    private static double CompensatedSum(IEnumerable<double> values)
    {
        double sum = 0;
        double compensation = 0;
        double simpleSum = 0;
        foreach (double value in values)
        {
            double corrected = value - compensation;
            double next = sum + corrected;
            compensation = (next - sum) - corrected;
            sum = next;
            simpleSum += value;
        }

        double total = sum - compensation;
        return double.IsNaN(total) && double.IsInfinity(simpleSum) ? simpleSum : total;
    }
}
