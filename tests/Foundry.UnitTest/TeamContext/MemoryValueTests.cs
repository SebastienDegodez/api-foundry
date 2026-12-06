using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The value a correction teaches (E4.2): the text the person wrote, a JSON string without its quotes, a scalar only,
/// bounded, never masked nor shaped as a secret (§11 Données); written into a memory file as YAML reads it back. Port of
/// MemoryValueTest.java.
/// </summary>
public sealed class MemoryValueTests
{
    [Theory]
    [InlineData("\"SOLD_OUT\"", "SOLD_OUT")]
    [InlineData("42", "42")]
    [InlineData("-1.5", "-1.5")]
    [InlineData("true", "true")]
    [InlineData("CUS-20931", "CUS-20931")]
    [InlineData("\"say \\\"hi\\\"\"", "say \"hi\"")]
    [InlineData("\"a\\\\b\"", "a\\b")]
    [InlineData("\"a\\/b\"", "a/b")]
    [InlineData("\"a\\nb\"", "\"a\\nb\"")]
    [InlineData("\"unclosed", "\"unclosed")]
    public void TheValueIsTheTextWrittenAJsonStringWithoutItsQuotes(string written, string learned)
    {
        Assert.Equal(new MemoryValue(learned), MemoryValue.Corrected(written));
    }

    [Theory]
    [InlineData("{\"id\":1}")]
    [InlineData(" [1, 2]")]
    [InlineData("null")]
    [InlineData("null ")]
    [InlineData("\"\"")]
    [InlineData("   ")]
    [InlineData("***")]
    [InlineData("xxxx")]
    [InlineData("XXXXXXXX")]
    [InlineData("REDACTED")]
    [InlineData("[masked]")]
    [InlineData("<hidden>")]
    [InlineData("••••")]
    [InlineData("####")]
    [InlineData("(removed)")]
    [InlineData("{filtered}")]
    [InlineData("ghp_aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    [InlineData("github_pat_aaaaaaaaaaaaaaaaaaaaaa")]
    [InlineData("AKIAABCDEFGHIJKLMNOP")]
    [InlineData("xoxb-1234567890-abc")]
    [InlineData("sk_live_aaaaaaaaaaaaaaaa")]
    [InlineData("AIzaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    [InlineData("eyJhbGciOiJI.eyJzdWIiOjEy.SflKxwRJSMeK")]
    [InlineData("-----BEGIN RSA PRIVATE KEY-----")]
    [InlineData("a\u0007b")]
    public void AnObjectAnArrayNullAMaskedOrSecretValueTeachesNothing(string written)
    {
        Assert.Null(MemoryValue.Corrected(written));
    }

    [Fact]
    public void NoValueTeachesNothing()
    {
        Assert.Null(MemoryValue.Corrected(null));
        Assert.Null(MemoryValue.Named(null));
    }

    [Fact]
    public void AValueHoldsAtMost128CharactersAndNoControlOne()
    {
        var longest = new string('a', 128);

        Assert.Equal(new MemoryValue(longest), MemoryValue.Named(longest));
        Assert.Null(MemoryValue.Named(longest + "a"));
        Assert.Null(MemoryValue.Named("a\tb"));
        Assert.Null(MemoryValue.Named("a\u0085b"));
        Assert.Null(MemoryValue.Named("a\u2028b"));
        Assert.Null(MemoryValue.Named("a\u2029b"));
        Assert.Null(MemoryValue.Named(" "));
        Assert.Throws<ArgumentException>(() => new MemoryValue(longest + "a"));
        Assert.Throws<ArgumentException>(() => new MemoryValue("a\nb"));
    }

    [Fact]
    public void ANamedValueIsNotCheckedForSecretsButTellsWhetherItIsSafe()
    {
        Assert.False(new MemoryValue("***").IsSafe());
        Assert.False(new MemoryValue("key ghp_aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa").IsSafe());
        Assert.True(new MemoryValue("CUS-20931").IsSafe());
        Assert.True(new MemoryValue("xxx").IsSafe());
        Assert.True(new MemoryValue("Max").IsSafe());
    }

    [Theory]
    [InlineData("CUS-20931", "CUS-20931")]
    [InlineData("42", "42")]
    [InlineData("-1.5", "-1.5")]
    [InlineData("0", "0")]
    [InlineData("a.b@c+d/e", "a.b@c+d/e")]
    [InlineData("yes", "\"yes\"")]
    [InlineData("No", "\"No\"")]
    [InlineData("true", "\"true\"")]
    [InlineData("null", "\"null\"")]
    [InlineData("off", "\"off\"")]
    [InlineData("007", "\"007\"")]
    [InlineData("1.", "\"1.\"")]
    [InlineData("-x", "\"-x\"")]
    [InlineData("SOLD OUT", "\"SOLD OUT\"")]
    [InlineData("a: b", "\"a: b\"")]
    [InlineData("say \"hi\"", "\"say \\\"hi\\\"\"")]
    [InlineData("a\\b", "\"a\\\\b\"")]
    [InlineData("_x", "\"_x\"")]
    public void AValueIsWrittenPlainWhenYamlReadsItBackAsTheSameText(string text, string item)
    {
        Assert.Equal(item, new MemoryValue(text).YamlItem());
    }
}
