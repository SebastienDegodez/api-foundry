using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// Property tests of <c>generators.format</c> v1 (PRD §9), each property checked on the values of many seeds:
/// combinatorial_economy of the test plan.
/// </summary>
public sealed class FormatGeneratorsTests
{
    private const int Seeds = 200;

    private static IEnumerable<int> SeedNumbers => Enumerable.Range(0, Seeds);

    public static TheoryData<string, string?, bool, string?, bool, string?> Ranges => new()
    {
        { "number", "0.01", false, "999.99", false, null },
        { "number", "0", true, "10", true, "2.5" },
        { "integer", "-5", false, null, false, "3" },
        { "integer", null, false, "7", true, null },
        { "number", null, false, null, false, null },
        { "integer", "10", false, "10", false, null },
        { "number", "1.005", false, "1.02", false, null },
        { "integer", "0", false, "100", false, "5.0" },
    };

    /// <summary>The patterns of the test, in .NET syntax (<c>(?&gt;b{2,})</c> is atomic), with a class escape inside brackets and its negation.</summary>
    public static TheoryData<string> GeneratedPatterns { get; } =
    [
        "^ORD-[0-9]{6}$",
        "[A-Z]{2}\\d{3,5}",
        "(abc|de)+x?",
        "^[^0-9]{4}$",
        "\\w+@\\w{2,}\\.com",
        "a.b*c{2,}",
        "(?:FR|BE)-[a-f\\d]{1,3}",
        "x\\.y\\-z\\s\\t",
        "^a+?(?>b{2,})[a-]{3}$",
        "[\\d]{3}",
        "x[^\\d]{3}",
    ];

    [Fact]
    public void AnIbanIsFrenchWithAValidMod97KeyAndRibKey()
    {
        Assert.All(SeedNumbers, number =>
        {
            var iban = Text(SeedOf(number), ValueLanguage.French, "iban", Text()).Replace(" ", string.Empty, StringComparison.Ordinal);
            Assert.True(Matches(iban, "FR[0-9]{25}"), iban);
            var moved = iban[4..] + "1527" + iban[2..4];
            Assert.True((int)(BigInteger.Parse(moved, CultureInfo.InvariantCulture) % 97) == 1, iban);
            var bban = iban[4..];
            var rib = (89L * Parse(bban[..5])) + (15L * Parse(bban[5..10])) + (3L * Parse(bban[10..21])) + Parse(bban[21..]);
            Assert.Equal(0, rib % 97);
        });
    }

    [Fact]
    public void ASirenAndASiretHaveAValidLuhnKey()
    {
        Assert.All(SeedNumbers, number =>
        {
            var seed = SeedOf(number);
            var siren = Text(seed, ValueLanguage.French, "siren", Text());
            var siret = Text(seed, ValueLanguage.French, "company_siret", Text());
            Assert.True(Matches(siren, "[0-9]{3} [0-9]{3} [0-9]{3}"), siren);
            Assert.True(Matches(siret, "[0-9]{3} [0-9]{3} [0-9]{3} [0-9]{5}"), siret);
            Assert.True(LuhnValid(siren.Replace(" ", string.Empty, StringComparison.Ordinal)), siren);
            Assert.True(LuhnValid(siret.Replace(" ", string.Empty, StringComparison.Ordinal)), siret);
            Assert.True(LuhnValid(siret.Replace(" ", string.Empty, StringComparison.Ordinal)[..9]), siret);
        });
    }

    [Fact]
    public void AnEmailIsOfTheExampleDomain()
    {
        Assert.All(SeedNumbers, number =>
        {
            var seed = SeedOf(number);
            Assert.True(Matches(Text(seed, ValueLanguage.French, "contact", Text("email")), "[a-z]+\\.[a-z]+@example\\.com"));
            Assert.True(Matches(Text(seed, ValueLanguage.English, "customerEmail", Text()), "[a-z]+\\.[a-z]+@example\\.com"));
        });
    }

    [Fact]
    public void ReservedRangesAreUsedForPhonesAndAddresses()
    {
        Assert.All(SeedNumbers, number =>
        {
            var seed = SeedOf(number);
            Assert.True(Matches(Text(seed, ValueLanguage.French, "phone", Text()), "\\+33 1 99 00 [0-9]{2} [0-9]{2}"));
            Assert.True(Matches(Text(seed, ValueLanguage.English, "phone_number", Text()), "\\+1 202 555 01[0-9]{2}"));
            var ip = Text(seed, ValueLanguage.French, "host", Text("ipv4"));
            Assert.True(Matches(ip, "192\\.0\\.2\\.[0-9]+"), ip);
            var last = Parse(ip["192.0.2.".Length..]);
            Assert.True(last >= 1 && last <= 254, ip);
            Assert.True(Matches(Text(seed, ValueLanguage.French, "link", Text("uri")), "https://example\\.com/link/[0-9]{4}"));
        });
    }

    [Fact]
    public void APostalCodeFollowsTheLanguage()
    {
        Assert.All(SeedNumbers, number =>
        {
            var seed = SeedOf(number);
            var french = Text(seed, ValueLanguage.French, "postal_code", Text());
            var american = Text(seed, ValueLanguage.English, "zipCode", Text());
            Assert.True(Matches(french, "[0-9]{5}"), french);
            var department = Parse(french[..2]);
            Assert.True(department >= 1 && department <= 95 && department != 20, french);
            Assert.True(Matches(american, "[1-9][0-9]{4}"), american);
        });
    }

    [Fact]
    public void NamesCountryAndCurrencyFollowTheLanguage()
    {
        Assert.All(SeedNumbers, number =>
        {
            var seed = SeedOf(number);
            Assert.Contains(Text(seed, ValueLanguage.French, "firstName", Text()), ValueLanguage.French.Names.First);
            Assert.Contains(Text(seed, ValueLanguage.English, "last_name", Text()), ValueLanguage.English.Names.Last);
            Assert.Equal("FR", Text(seed, ValueLanguage.French, "country", Text()));
            Assert.Equal("USD", Text(seed, ValueLanguage.English, "currency", Text()));
        });
    }

    [Fact]
    public void AUuidIsOfVersion4AndDatesFallInTheWindow()
    {
        Assert.All(SeedNumbers, number =>
        {
            var seed = SeedOf(number);
            var uuid = Text(seed, ValueLanguage.French, "id", Text("uuid"));
            var date = Text(seed, ValueLanguage.French, "day", Text("date"));
            var dateTime = Text(seed, ValueLanguage.French, "at", Text("date-time"));
            Assert.True(Guid.TryParseExact(uuid, "D", out _), uuid);
            Assert.Equal('4', uuid[14]);
            Assert.Contains(uuid[19], "89ab");
            Assert.True(Matches(date, "2026-[0-9]{2}-[0-9]{2}"), date);
            Assert.True(Matches(dateTime, "2026-[0-9]{2}-[0-9]{2}T(0[89]|1[0-7]):(00|15|30|45):00Z"), dateTime);
        });
    }

    [Theory]
    [MemberData(nameof(GeneratedPatterns))]
    public void ATextMatchesItsPattern(string pattern)
    {
        Assert.All(Enumerable.Range(0, 25), number =>
        {
            var value = Text(SeedOf(number), ValueLanguage.French, "reference", WithPattern(pattern));
            Assert.True(UserPattern.Compile(pattern)!.Finds(value), pattern + " " + value);
        });
    }

    [Fact]
    public void ARepetitionDrawsItsCountWithinItsBounds()
    {
        var codes = Enumerable.Range(0, Seeds).Select(number => Text(SeedOf(number), ValueLanguage.French, "code", WithPattern("^a?b*c+$"))).ToHashSet();
        foreach (var code in codes)
        {
            Assert.True(Matches(code, "a?b{0,3}c{1,4}"), code);
        }
        Assert.True(codes.Any(code => code.StartsWith('a')), "a? writes a sometimes");
        Assert.True(codes.Any(code => !code.StartsWith('a')), "a? leaves a out sometimes");
        Assert.True(codes.Any(code => !code.Contains('b', StringComparison.Ordinal)), "b* writes no b sometimes");
        Assert.True(codes.Any(code => code.Contains("bbb", StringComparison.Ordinal)), "b* writes up to three b");
        Assert.True(codes.Any(code => code.Contains("cccc", StringComparison.Ordinal)), "c+ writes up to four c");
    }

    [Fact]
    public void APatternTakesPrecedenceOverTheFormatAndTheName()
    {
        var schema = new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(new SchemaType("string", "email"), SchemaMembers.None()),
            new SchemaConstraints(NumericRange.None(), "^ORD-[0-9]{6}$"));
        Assert.True(Matches(Text(new Seed("4211"), ValueLanguage.French, "iban", schema), "ORD-[0-9]{6}"));
    }

    [Fact]
    public void ARepetitionBetweenTwoCountsDrawsUpToTheSecondNotJustAFewMoreThanTheFirst()
    {
        var codes = Enumerable.Range(0, Seeds).Select(number => Text(SeedOf(number), ValueLanguage.French, "code", WithPattern("^a{2,8}$"))).ToHashSet();

        Assert.All(codes, code => Assert.True(Matches(code, "a{2,8}"), code));
        Assert.Contains(codes, code => code.Length > 5);
    }

    [Fact]
    public void AnAnchorInTheMiddleOfAPatternGivesNoValueSinceNoTextCanBeFoundByIt()
    {
        Assert.Null(Generate(new Seed("4211"), ValueLanguage.French, "code", WithPattern("a$b")));
    }

    [Fact]
    public void AFormatTakesPrecedenceOverTheName()
    {
        var value = Text(new Seed("4211"), ValueLanguage.French, "iban", Text("email"));

        Assert.Contains('@', value);
        Assert.False(value.StartsWith("FR", StringComparison.Ordinal), value);
    }

    [Fact]
    public void AnUnreadablePatternGivesNoValue()
    {
        string[] unreadable = ["(?=a)b", "(a)\\1", "\\bword", "\\p{L}+", "[a-", "a{2", "*a", "a{3,1}", "[^\\w\\s]", "(ab"];
        foreach (var pattern in unreadable)
        {
            Assert.True(Generate(new Seed("4211"), ValueLanguage.French, "code", WithPattern(pattern)) is null, pattern);
        }
    }

    [Fact]
    public void ARepetitionTooLongForAnExampleIsBoundedOrGivesNoValue()
    {
        var seed = new Seed("4211");
        Assert.True(Matches(Text(seed, ValueLanguage.French, "code", WithPattern("^a{0,2147483647}$")), "a{0,1000}"));
        Assert.True(Matches(Text(seed, ValueLanguage.French, "code", WithPattern("^[0-9]{2,2000000000}$")), "[0-9]{2,1000}"));
        Assert.True(Matches(Text(seed, ValueLanguage.French, "code", WithPattern("^a{1000}$")), "a{1000}"));
        foreach (var pattern in new[] { "a{1001}", "(?:(?:(?:a{1000}){1000}){1000}){1000}" })
        {
            Assert.True(Generate(seed, ValueLanguage.French, "code", WithPattern(pattern)) is null, pattern);
        }
    }

    [Theory]
    [MemberData(nameof(Ranges))]
    public void ANumberRespectsItsBoundsAndStep(string type, string? minimum, bool exclusiveMinimum, string? maximum, bool exclusiveMaximum, string? multipleOf)
    {
        var range = new NumericRange(Bound(minimum, exclusiveMinimum), Bound(maximum, exclusiveMaximum), multipleOf is null ? null : decimal.Parse(multipleOf, NumberStyles.Float, CultureInfo.InvariantCulture));
        var step = multipleOf is null ? (type == "integer" ? 1m : 0.01m) : decimal.Parse(multipleOf, NumberStyles.Float, CultureInfo.InvariantCulture);
        foreach (var seedNumber in Enumerable.Range(0, Seeds))
        {
            var json = Generate(SeedOf(seedNumber), ValueLanguage.French, "amount", Number(type, range))!.Value.Json;
            var value = decimal.Parse(json, NumberStyles.Float, CultureInfo.InvariantCulture);
            Assert.True(range.Minimum is not { } least || (least.Exclusive ? value > least.Value : value >= least.Value), json);
            Assert.True(range.Maximum is not { } most || (most.Exclusive ? value < most.Value : value <= most.Value), json);
            Assert.Equal(0m, value % step);
            Assert.Equal(type == "integer", !json.Contains('.', StringComparison.Ordinal));
        }
    }

    [Theory]
    [InlineData("integer", "1", false, "3", false, new[] { "2" })]
    [InlineData("integer", "0", true, "4", true, new[] { "2" })]
    [InlineData("integer", "1", false, null, false, new string[0])]
    [InlineData("integer", null, false, "9", false, new string[0])]
    [InlineData("integer", "1", false, "2", false, new[] { "1", "2" })]
    [InlineData("integer", "7", false, "7", false, new[] { "7" })]
    public void ANumberIsNoBoundaryValueWhenItsRangeHoldsAnother(string type, string? minimum, bool exclusiveMinimum, string? maximum, bool exclusiveMaximum, string[] drawn)
    {
        var range = new NumericRange(Bound(minimum, exclusiveMinimum), Bound(maximum, exclusiveMaximum));
        var values = Enumerable.Range(0, Seeds).Select(seed => Generate(SeedOf(seed), ValueLanguage.French, "size", Number(type, range))!.Value).ToHashSet();

        if (drawn.Length > 0)
        {
            Assert.Equal(drawn, values.Select(value => value.Json).Order(StringComparer.Ordinal));
        }
        else
        {
            Assert.DoesNotContain(values, value => range.BoundaryValues().Any(boundary => boundary.Value().Equals(value)));
        }
    }

    [Fact]
    public void ANumberWithoutBoundsSpansOneHundredStepsFromOne()
    {
        foreach (var seedNumber in Enumerable.Range(0, Seeds))
        {
            var value = decimal.Parse(Generate(SeedOf(seedNumber), ValueLanguage.French, "count", Number("integer", NumericRange.None()))!.Value.Json, NumberStyles.Float, CultureInfo.InvariantCulture);
            Assert.True(value >= 1m && value <= 100m);
        }
    }

    [Fact]
    public void AnEmptyRangeOrAFractionalIntegerStepGivesNoValue()
    {
        var empty = new NumericRange(Bound("5", true), Bound("5", false), null);
        var fractional = new NumericRange(null, null, 0.5m);
        Assert.Null(Generate(new Seed("4211"), ValueLanguage.French, "n", Number("integer", empty)));
        Assert.Null(Generate(new Seed("4211"), ValueLanguage.French, "n", Number("integer", fractional)));
        Assert.Null(Generate(new Seed("4211"), ValueLanguage.French, "n", Number("boolean", empty)));
    }

    [Fact]
    public void AStepThatIsNotPositiveGivesNoValue()
    {
        foreach (var step in new[] { "0", "-0.5" })
        {
            Assert.True(
                Generate(
                    new Seed("4211"),
                    ValueLanguage.French,
                    "amount",
                    Number("number", new NumericRange(Bound("1", false), Bound("10", false), decimal.Parse(step, NumberStyles.Float, CultureInfo.InvariantCulture)))) is null,
                step);
        }
    }

    [Fact]
    public void ANameOrFormatGivesTextOnlyToAStringOrAnUntypedField()
    {
        var seed = new Seed("4211");
        var untyped = new SchemaSpecification(DeclaredValues.None(), new SchemaStructure(new SchemaType((string?)null, null), SchemaMembers.None()));
        Assert.EndsWith("@example.com", Text(seed, ValueLanguage.French, "email", untyped), StringComparison.Ordinal);
        Assert.True(Matches(Generate(seed, ValueLanguage.French, "phone", Number("integer", NumericRange.None()))!.Value.Json, "[0-9]+"));
        Assert.Null(Generate(seed, ValueLanguage.French, "email", Number("boolean", NumericRange.None())));
    }

    [Fact]
    public void ATeamLanguageOfFrIsFrenchAndAnyOtherEnglish()
    {
        Assert.Equal(ValueLanguage.French, ValueLanguage.Of("fr"));
        Assert.Equal(ValueLanguage.English, ValueLanguage.Of("en"));
        Assert.Equal("EUR", ValueLanguage.French.Currency());
        Assert.Equal("US", ValueLanguage.English.Country());
    }

    [Fact]
    public void TheSameSeedGivesTheSameValuesAndAnotherSeedOthers()
    {
        string[] fields = ["iban", "email", "siret", "phone"];
        var first = fields.Select(name => Text(new Seed("4211"), ValueLanguage.French, name, Text())).ToList();
        var again = fields.Select(name => Text(new Seed("4211"), ValueLanguage.French, name, Text())).ToList();
        var other = fields.Select(name => Text(new Seed("4212"), ValueLanguage.French, name, Text())).ToList();
        Assert.Equal(first, again);
        Assert.NotEqual(first, other);
    }

    private static Seed SeedOf(int number) => new((4211 + number).ToString(CultureInfo.InvariantCulture));

    private static long Parse(string digits) => long.Parse(digits, CultureInfo.InvariantCulture);

    /// <summary>Whether the expression matches the whole text.</summary>
    private static bool Matches(string text, string pattern) => Regex.IsMatch(text, "\\A(?:" + pattern + ")\\z");

    /// <summary>The Luhn check written from its definition, apart from the generator's.</summary>
    private static bool LuhnValid(string digits)
    {
        var sum = 0;
        var doubled = false;
        foreach (var character in digits.Reverse())
        {
            var digit = character - '0';
            sum += doubled ? (digit * 2 > 9 ? (digit * 2) - 9 : digit * 2) : digit;
            doubled = !doubled;
        }
        return sum % 10 == 0;
    }

    private static string Text(Seed seed, ValueLanguage language, string name, SchemaSpecification schema)
    {
        var json = Generate(seed, language, name, schema)?.Value.Json ?? throw new Xunit.Sdk.XunitException(name);
        return Regex.Replace(
            json[1..^1],
            "\\\\u([0-9a-f]{4})",
            escape => char.ConvertFromUtf32(int.Parse(escape.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture)));
    }

    private static ResolvedValue? Generate(Seed seed, ValueLanguage language, string name, SchemaSpecification schema)
    {
        var field = new ValueField(new OperationKey("POST /orders"), ValuePath.RequestBody().Property(name), name, schema, null);
        return new FormatGenerators(seed, language, new SeededDrawSource()).ValueOf(field)
            ?? new GuessedNumbers(seed, new SeededDrawSource()).ValueOf(field);
    }

    private static SchemaSpecification Text() => Text(null);

    private static SchemaSpecification Text(string? format) =>
        new(DeclaredValues.None(), new SchemaStructure(new SchemaType("string", format), SchemaMembers.None()));

    private static SchemaSpecification WithPattern(string pattern) =>
        new(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()),
            new SchemaConstraints(NumericRange.None(), pattern));

    private static SchemaSpecification Number(string type, NumericRange range) =>
        new(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of(type), SchemaMembers.None()),
            new SchemaConstraints(range, (string?)null));

    private static NumericBound? Bound(string? value, bool exclusive) => value is null ? null : new NumericBound(decimal.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture), exclusive);
}
