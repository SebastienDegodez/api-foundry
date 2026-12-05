using System.Text;
using Foundry.Application.Traffic;
using Foundry.Infrastructure.HarImport;

namespace Foundry.UnitTest.HarImport;

/// <summary>
/// What the Java reader got from the JDK and Jackson without writing it, and the .NET port writes by hand
/// (<see cref="JavaUri"/>, <see cref="MimeBase64"/>, <see cref="JacksonUtf8"/>, <see cref="JsonSource"/>): each expected
/// value is what the Java <c>HarRecordings</c> gave for the same file (JDK 21, jackson-core 2.21), so that no Gherkin
/// scenario and no Java test has to reach these branches.
/// </summary>
public sealed class HarRecordingsJdkParityTests
{
    private readonly HarRecordings reader = new(2_000, 256);

    [Theory]
    [InlineData("http://api.local", "api.local /")]
    [InlineData("http://api.local?", "api.local / ?")]
    [InlineData("http://api.local/a?b?c#d", "api.local /a ?b?c")]
    [InlineData("Https://API.Local:8443/x", "api.local /x")]
    [InlineData("http://user:pw@api.local:/a", "api.local /a")]
    [InlineData("http://api.local/%C3%A9?q=é", "api.local /%C3%A9 ?q=é")]
    [InlineData("http://api.local/a?x=[1]", "api.local /a ?x=[1]")]
    [InlineData("http://1a.b./x", "1a.b. /x")]
    [InlineData("http://0000255.1.1.1/a", "0000255.1.1.1 /a")]
    [InlineData("http://[fe80::1%eth0]/a", "[fe80::1%eth0] /a")]
    [InlineData("http://[1:2:3:4:5:6:1.2.3.4]/a", "[1:2:3:4:5:6:1.2.3.4] /a")]
    [InlineData("http://my_host.local/a", null)]
    [InlineData("http://bad-.local/a", null)]
    [InlineData("http://a.1/x", null)]
    [InlineData("http://1.2.3.256/a", null)]
    [InlineData("http://api.local:99999999999/a", null)]
    [InlineData("http://api.local/a b", null)]
    [InlineData("http://api.local/a%zz", null)]
    [InlineData("http://api.local/a{b}", null)]
    [InlineData("http://api.local/a\u00a0b", null)]
    [InlineData("http://[1:2:3:4:5:6:7]/a", null)]
    [InlineData("http:///a", null)]
    [InlineData(" http://api.local/a", null)]
    public void AUrlIsReadAsJavaNetUriReadsIt(string url, string? call)
    {
        var recording = reader.Recording(Har(Entry(Json(url), "200", "")));

        var target = recording.Calls.Select(found =>
            found.Host.Value + " " + found.Exchange.Request.Line.Target.Path
            + (found.Exchange.Request.Line.Target.Query is { } query ? " ?" + query : "")).SingleOrDefault();
        Assert.Equal(call, target);
    }

    [Theory]
    [InlineData("\" 200 \"", 200)]
    [InlineData("\"+200\"", 200)]
    [InlineData("\"0200\"", 200)]
    [InlineData("\"\uff12\uff10\uff10\"", 200)]
    [InlineData("\"-200\"", null)]
    [InlineData("200.0", null)]
    [InlineData("\"2147483648\"", null)]
    [InlineData("\"\u00a0200\"", null)]
    [InlineData("true", null)]
    public void AStatusIsReadAsIntegerParseIntReadsIt(string status, int? read)
    {
        var recording = reader.Recording(Har(Entry("\"http://api.local/a\"", status, "")));

        Assert.Equal(read, recording.Calls.Select(found => (int?)found.Exchange.Response.Status.Value).SingleOrDefault());
    }

    [Theory]
    [InlineData("eyJhIjoxfQ", "{\"a\":1}")]
    [InlineData("eyJh IjoxfQ==", "{\"a\":1}")]
    [InlineData("YWJj\\r\\nZGVm", "abcdef")]
    [InlineData("\u00e9\u20aceyJ9", "{\"}")]
    [InlineData("AB==@@", "\0")]
    [InlineData("YQ===", "a")]
    [InlineData("AB=", null)]
    [InlineData("AB==CD", null)]
    [InlineData("A", null)]
    [InlineData("-_8=", null)]
    [InlineData("7aCA", null)]
    public void ABase64BodyIsDecodedAsJavaMimeDecoderDecodesIt(string encoded, string? body)
    {
        var content = ",\"content\":{\"encoding\":\"base64\",\"text\":\"" + encoded + "\"}";

        var recording = reader.Recording(Har(Entry("\"http://api.local/a\"", "200", content)));

        Assert.Equal(body, recording.Calls[0].Exchange.Response.Message.Body?.Content);
    }

    [Theory]
    [InlineData("C0 80", "\u0000")]
    [InlineData("EF BF BF", "\uffff")]
    [InlineData("F0 9F 98 80", "\ud83d\ude00")]
    [InlineData("ED A0 80", null)]
    [InlineData("C3 41", null)]
    [InlineData("80", null)]
    [InlineData("F8 88 80 80 80", null)]
    public void AHeaderValueIsDecodedAsJacksonDecodesUtf8(string bytes, string? value)
    {
        var file = Concat(
            "{\"log\":{\"entries\":[{\"request\":{\"method\":\"GET\",\"url\":\"http://a.b/\",\"headers\":[{\"name\":\"x\",\"value\":\"",
            bytes,
            "\"}]},\"response\":{\"status\":200}}]}}");

        if (value is null)
        {
            Assert.Throws<RecordingNotReadableException>(() => reader.Recording(file));
            return;
        }

        Assert.Equal(value, reader.Recording(file).Calls[0].Exchange.Request.Message.Headers.Values["x"]);
    }

    [Theory]
    [InlineData("ED A0 80", true)]
    [InlineData("C0 80", true)]
    [InlineData("C3 41", false)]
    [InlineData("FE", false)]
    public void ASkippedStringIsCheckedOnlyForItsUtf8StartAndContinuationBytes(string bytes, bool readable)
    {
        var file = Concat("{\"log\":{\"entries\":[]},\"s\":\"", bytes, "\"}");

        if (readable)
        {
            Assert.Empty(reader.Recording(file).Calls);
            return;
        }

        Assert.Throws<RecordingNotReadableException>(() => reader.Recording(file));
    }

    [Theory]
    [InlineData("\"" + "n" + "\":1", true)]
    [InlineData("\"s\":\"\\q\"", false)]
    [InlineData("\"s\":\"a\tb\"", false)]
    [InlineData("\"n\":01", false)]
    public void TheJsonIsStrictAsJacksonDefaultsAre(string member, bool readable)
    {
        var file = Encoding.UTF8.GetBytes("{\"log\":{\"entries\":[]}," + member + "}");

        if (readable)
        {
            Assert.Empty(reader.Recording(file).Calls);
            return;
        }

        Assert.Throws<RecordingNotReadableException>(() => reader.Recording(file));
    }

    [Fact]
    public void ANumberOrANamePastJacksonsDefaultBoundIsNoHar()
    {
        Assert.Empty(reader.Recording(Member("\"n\":-" + new string('1', 400))).Calls);
        Assert.Throws<RecordingNotReadableException>(() => reader.Recording(Member("\"n\":1." + new string('1', 400))));
        Assert.Empty(reader.Recording(Member("\"" + new string('n', 50_000) + "\":1")).Calls);
        Assert.Throws<RecordingNotReadableException>(() => reader.Recording(Member("\"" + string.Concat(Enumerable.Repeat("\\u20ac", 16_667)) + "\":1")));
    }

    [Fact]
    public void AStringItSkipsIsNotBoundedByTheValueLength()
    {
        Assert.Empty(reader.Recording(Member("\"s\":\"" + new string('x', HarRecordings.MostValueCharacters + 5) + "\"")).Calls);
    }

    [Theory]
    [InlineData("utf-8-bom")]
    [InlineData("utf-16le")]
    [InlineData("utf-16be-bom")]
    [InlineData("utf-32le")]
    [InlineData("utf-32be-bom")]
    public void AFileInAnotherUnicodeEncodingIsDetectedAsJacksonDetectsIt(string encoding)
    {
        var text = "{\"log\":{\"entries\":[" + Entry("\"http://api.local/a\"", "200", "") + "]}}";
        var file = encoding switch
        {
            "utf-8-bom" => [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes(text)],
            "utf-16le" => Encoding.Unicode.GetBytes(text),
            "utf-16be-bom" => [0xFE, 0xFF, .. Encoding.BigEndianUnicode.GetBytes(text)],
            "utf-32le" => Encoding.UTF32.GetBytes(text),
            _ => [0x00, 0x00, 0xFE, 0xFF, .. new UTF32Encoding(bigEndian: true, byteOrderMark: false).GetBytes(text)],
        };

        Assert.Single(reader.Recording(file).Calls);
    }

    [Fact]
    public void AnUnusualUcs4OrderIsNoHar()
    {
        Assert.Throws<RecordingNotReadableException>(() => reader.Recording(new byte[] { 0x00, 0x00, 0xFF, 0xFE, 0x00, 0x00, 0x00, 0x7B }));
    }

    private static string Entry(string url, string status, string content) =>
        "{\"request\":{\"method\":\"GET\",\"url\":" + url + ",\"headers\":[]},\"response\":{\"status\":" + status + ",\"headers\":[]" + content + "}}";

    private static string Json(string text) => "\"" + text.Replace("\\", "\\\\", StringComparison.Ordinal) + "\"";

    private static byte[] Har(string entry) => Encoding.UTF8.GetBytes("{\"log\":{\"entries\":[" + entry + "]}}");

    private static byte[] Member(string member) => Encoding.UTF8.GetBytes("{\"log\":{\"entries\":[]}," + member + "}");

    private static byte[] Concat(string before, string hex, string after) =>
        [.. Encoding.UTF8.GetBytes(before), .. hex.Split(' ').Select(pair => Convert.ToByte(pair, 16)), .. Encoding.UTF8.GetBytes(after)];
}
