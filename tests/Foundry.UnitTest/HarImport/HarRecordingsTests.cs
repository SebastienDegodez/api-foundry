using System.Text;
using Foundry.Application.Traffic;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.HarImport;

namespace Foundry.UnitTest.HarImport;

/// <summary>
/// The HAR reader on the reference <c>pastry-session.har</c> a browser exported (E2.17) and on untrusted files: what is
/// not a HAR, too many entries, too deep, bodies past their bound or not text.
/// </summary>
public sealed class HarRecordingsTests
{
    private const int Entries = 2_000;
    private const int BodyLimit = 256;

    private readonly HarRecordings reader = new(Entries, BodyLimit);

    [Fact]
    public async Task TheReferenceSessionGives24CallsOf18ToApiPastryAnd6ToItsCdn()
    {
        var recording = await reader.RecordingAsync(Reference("pastry-session.har"), TestContext.Current.CancellationToken);

        Assert.Equal(24, recording.Calls.Count);
        Assert.Equal(0, recording.Ignored.Count);
        Assert.Equal(
            new Dictionary<HostName, int> { [new HostName("api-pastry.preprod.local")] = 18, [new HostName("cdn.preprod.local")] = 6 },
            recording.Calls.GroupBy(call => call.Host).ToDictionary(group => group.Key, group => group.Count()));
        var eclair = recording.Calls[2].Exchange;
        Assert.Equal("GET", eclair.Request.Line.Method.Value);
        Assert.Equal("/pastry/Eclair%20Cafe", eclair.Request.Line.Target.Path);
        Assert.Equal(200, eclair.Response.Status.Value);
        Assert.Equal(["accept", "accept-language", "user-agent"], eclair.Request.Message.Headers.Values.Keys);
        Assert.Equal("application/json", eclair.Response.Message.Headers.Values["content-type"]);
        Assert.Contains("\"Eclair Cafe\"", eclair.Response.Message.Body!.Content, StringComparison.Ordinal);
        Assert.False(recording.ExposedCredentials().Any);
    }

    [Fact]
    public async Task ABase64TextBodyIsDecodedAndABinaryOneLeftOut()
    {
        var recording = await reader.RecordingAsync(Reference("pastry-session.har"), TestContext.Current.CancellationToken);

        var pastries = recording.Within(ServedHosts.Named(["api-pastry.preprod.local"])).Exchanges.All.ToList();
        Assert.Equal(18, pastries.Count);
        Assert.All(pastries, exchange => Assert.True(exchange.IsComplete));
        var logo = recording.Calls.First(call => call.Exchange.Request.Line.Target.Path == "/assets/logo.png").Exchange;
        Assert.Null(logo.Response.Message.Body);
    }

    [Fact]
    public async Task TheAuthorizationHeadersOfTheSessionWithATokenAreExposed()
    {
        var recording = await reader.RecordingAsync(Reference("pastry-session-with-token.har"), TestContext.Current.CancellationToken);

        Assert.Equal(["authorization"], recording.ExposedCredentials().Headers);
    }

    [Fact]
    public async Task AnEntryThatIsNoHttpCallIsIgnoredAndCounted()
    {
        var recording = await reader.RecordingAsync(Har(
            Entry("GET", "http://api.local/a", 0), Entry("GET", "ws://api.local/socket", 101), Entry("", "http://api.local/b", 200),
            Entry("GET", "/relative", 200), Entry("GET", "http://api.local/b?size=S&x=%2F", 200)), TestContext.Current.CancellationToken);

        Assert.Equal(4, recording.Ignored.Count);
        Assert.Single(recording.Calls);
        Assert.Equal("size=S&x=%2F", recording.Calls[0].Exchange.Request.Line.Target.Query);
    }

    [Fact]
    public async Task ARepeatedHeaderIsJoinedAndABodyPastItsBoundLeftOut()
    {
        var entry = "{\"request\":{\"method\":\"post\",\"url\":\"https://API.local\",\"headers\":["
            + "{\"name\":\"Accept\",\"value\":\"a\"},{\"name\":\"accept\",\"value\":\"b\"}],"
            + "\"postData\":{\"text\":\"" + new string('x', BodyLimit + 1) + "\"}},"
            + "\"response\":{\"status\":201,\"headers\":[],\"content\":{\"text\":\"" + new string('y', BodyLimit) + "\"}}}";

        var exchange = (await reader.RecordingAsync(Har(entry), TestContext.Current.CancellationToken)).Calls[0].Exchange;

        Assert.Equal("POST", exchange.Request.Line.Method.Value);
        Assert.Equal("/", exchange.Request.Line.Target.Path);
        Assert.Equal("a, b", exchange.Request.Message.Headers.Values["accept"]);
        Assert.Null(exchange.Request.Message.Body);
        Assert.Equal(BodyLimit, exchange.Response.Message.Body!.Content.Length);
    }

    [Fact]
    public async Task ABase64BodyWhoseDecodedLengthPassesTheBoundIsLeftOutBeforeItIsDecoded()
    {
        var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(new string('z', BodyLimit * 6)));
        var within = Convert.ToBase64String(Encoding.UTF8.GetBytes(new string('é', BodyLimit / 2)));

        var recording = await reader.RecordingAsync(Har(Base64Entry(encoded), Base64Entry(within), Base64Entry("@@@")), TestContext.Current.CancellationToken);

        Assert.Null(recording.Calls[0].Exchange.Response.Message.Body);
        Assert.Equal(new string('é', BodyLimit / 2), recording.Calls[1].Exchange.Response.Message.Body!.Content);
        Assert.Null(recording.Calls[2].Exchange.Response.Message.Body);
    }

    [Fact]
    public async Task MoreEntriesThanTheBoundAreRefused()
    {
        var small = new HarRecordings(2, BodyLimit);
        var entry = Entry("GET", "http://api.local/a", 200);

        Assert.Equal(2, (await small.RecordingAsync(Har(entry, entry), TestContext.Current.CancellationToken)).Calls.Count);
        var refusal = await Assert.ThrowsAsync<RecordingTooLargeException>(() => small.RecordingAsync(Har(entry, entry, entry), TestContext.Current.CancellationToken).AsTask());
        Assert.Equal((RecordingBound.Entries, 2L), (refusal.Bound, refusal.Limit));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{\"log\":{}}")]
    [InlineData("{\"log\":[]}")]
    [InlineData("{\"log\":{\"entries\":{}}}")]
    [InlineData("{\"other\":1}")]
    [InlineData("{\"log\":{\"entries\":[")]
    [InlineData("{\"log\":{\"entries\":[{\"request\":\"x\"}]}}x")]
    public async Task WhatIsNotAHarIsRefused(string file)
    {
        await Assert.ThrowsAsync<RecordingNotReadableException>(() => reader.RecordingAsync(Bytes(file), TestContext.Current.CancellationToken).AsTask());
    }

    [Fact]
    public async Task AFileNestedDeeperThanTheBoundIsRefusedWithoutQuotingIt()
    {
        var deep = "{\"log\":{\"entries\":[" + new string('[', 40) + "\"secret\"" + new string(']', 40) + "]}}";

        var refusal = await Assert.ThrowsAsync<RecordingNotReadableException>(() => reader.RecordingAsync(Bytes(deep), TestContext.Current.CancellationToken).AsTask());
        Assert.DoesNotContain("secret", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OtherFieldsAreSkippedAndAnEntryWithoutRequestIsIgnored()
    {
        const string File = "{\"version\":1,\"log\":{\"creator\":{\"name\":\"x\"},\"pages\":[{}],\"entries\":[{}],"
            + "\"comment\":\"c\"},\"after\":[1,2]}";

        var recording = await reader.RecordingAsync(Bytes(File), TestContext.Current.CancellationToken);

        Assert.Empty(recording.Calls);
        Assert.Equal(1, recording.Ignored.Count);
    }

    [Fact]
    public async Task AnEntryFullOfFieldsNoExchangeNeedsIsWalkedWithoutBeingHeld()
    {
        var flat = "{\"_x\":[" + string.Join(",", Enumerable.Repeat("{}", 400_000)) + "],"
            + "\"request\":{\"method\":\"GET\",\"url\":\"http://api.local/a\",\"headers\":[],\"extra\":["
            + string.Join(",", Enumerable.Repeat("[1,{\"a\":[]}]", 100_000)) + "]},"
            + "\"response\":{\"status\":200,\"headers\":{\"not\":\"an array\"},\"content\":{\"text\":{\"nested\":1}}}}";
        var file = Har(flat);
        _ = await reader.RecordingAsync(file, TestContext.Current.CancellationToken);
        var before = GC.GetAllocatedBytesForCurrentThread();

        var recording = await reader.RecordingAsync(file, TestContext.Current.CancellationToken);

        // Allocations of this thread only: no other test, GC timing or machine load moves it. A reader that built the
        // fields it skips would allocate many times the file; one that walks them allocates a few times its size (about 4x measured, the bound is 8x).
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Single(recording.Calls);
        Assert.Null(recording.Calls[0].Exchange.Response.Message.Body);
        Assert.True(allocated < 8L * file.Length, "allocated " + allocated + " bytes to walk " + file.Length);
    }

    [Fact]
    public async Task AtMost512HeadersOfAMessageAreRead()
    {
        var headers = string.Join(",", Enumerable.Range(0, 600).Select(index => "{\"name\":\"x-h" + index + "\",\"value\":\"v\"}"));
        var entry = "{\"request\":{\"method\":\"GET\",\"url\":\"http://api.local/a\",\"headers\":[" + headers
            + "]},\"response\":{\"status\":200,\"headers\":[]}}";

        var recording = await reader.RecordingAsync(Har(entry), TestContext.Current.CancellationToken);

        Assert.Equal(HarRecordings.MostHeaders, recording.Calls[0].Exchange.Request.Message.Headers.Values.Count);
    }

    [Fact]
    public async Task AValueLongerThanAnyBodyRefusesTheFileAsTooLarge()
    {
        var entry = "{\"request\":{\"method\":\"GET\",\"url\":\"http://api.local/a\"},\"response\":{\"status\":200,"
            + "\"content\":{\"text\":\"" + new string('z', HarRecordings.MostValueCharacters + 1) + "\"}}}";

        var refusal = await Assert.ThrowsAsync<RecordingTooLargeException>(() => reader.RecordingAsync(Har(entry), TestContext.Current.CancellationToken).AsTask());
        Assert.Equal(RecordingBound.ValueCharacters, refusal.Bound);
    }

    [Fact]
    public async Task ManyHeadersArraysInOneRequestAreRefusedBeforeTheirHeadersAreRead()
    {
        var headers = "\"headers\":[" + string.Join(",", Enumerable.Repeat("{\"name\":\"x-h\",\"value\":\"v\"}", HarRecordings.MostHeaders)) + "]";
        var entry = "{\"request\":{\"method\":\"GET\",\"url\":\"http://api.local/a\","
            + string.Join(",", Enumerable.Repeat(headers, 200)) + "},\"response\":{\"status\":200}}";

        var refusal = await Assert.ThrowsAsync<RecordingFieldRepeatedException>(() => reader.RecordingAsync(Har(entry), TestContext.Current.CancellationToken).AsTask());
        Assert.Equal("request.headers", refusal.Field);
        Assert.DoesNotContain("x-h", refusal.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{\"log\":{\"entries\":[]},\"log\":{\"entries\":[]}}")]
    [InlineData("{\"log\":{\"entries\":[],\"entries\":[]}}")]
    [InlineData("{\"log\":{\"entries\":[{\"request\":{},\"request\":{}}]}}")]
    [InlineData("{\"log\":{\"entries\":[{\"response\":{\"status\":200,\"status\":404}}]}}")]
    [InlineData("{\"log\":{\"entries\":[{\"response\":{\"content\":{},\"content\":{}}}]}}")]
    [InlineData("{\"log\":{\"entries\":[{\"response\":{\"content\":{\"text\":\"a\",\"text\":\"b\"}}}]}}")]
    [InlineData("{\"log\":{\"entries\":[{\"request\":{\"headers\":[{\"name\":\"a\",\"name\":\"b\"}]}}]}}")]
    public async Task AFieldTheReaderReadsNamedTwiceInOneObjectIsRefused(string file)
    {
        await Assert.ThrowsAsync<RecordingFieldRepeatedException>(() => reader.RecordingAsync(Bytes(file), TestContext.Current.CancellationToken).AsTask());
    }

    [Fact]
    public async Task UnknownFieldsNamedTwiceAreSkippedAsAnyOther()
    {
        var recording = await reader.RecordingAsync(Bytes("{\"log\":{\"x\":1,\"x\":2,\"entries\":[{\"_t\":1,\"_t\":2,"
            + "\"request\":{\"method\":\"GET\",\"url\":\"http://api.local/a\"},\"response\":{\"status\":200}}]}}"), TestContext.Current.CancellationToken);

        Assert.Single(recording.Calls);
    }

    [Fact]
    public async Task OneHeaderRepeatedUpToTheBoundIsJoinedOnceAndTheHeadersOfAMessageAreBounded()
    {
        var value = new string('v', 1024);
        var repeated = string.Join(",", Enumerable.Repeat("{\"name\":\"x-h\",\"value\":\"" + value + "\"}", HarRecordings.MostHeaders));
        var recording = await reader.RecordingAsync(Har("{\"request\":{\"method\":\"GET\",\"url\":\"http://api.local/a\","
            + "\"headers\":[" + repeated + "]},\"response\":{\"status\":200}}"), TestContext.Current.CancellationToken);
        Assert.Equal(
            (HarRecordings.MostHeaders * (value.Length + 2)) - 2,
            recording.Calls[0].Exchange.Request.Message.Headers.Values["x-h"].Length);

        var large = new string('w', HarRecordings.MostValueCharacters / 2);
        var twoLarge = "{\"name\":\"x-a\",\"value\":\"" + large + "\"},{\"name\":\"x-b\",\"value\":\"" + large + "\"}";
        var refusal = await Assert.ThrowsAsync<RecordingTooLargeException>(() => reader.RecordingAsync(Har("{\"request\":{\"method\":\"GET\","
            + "\"url\":\"http://api.local/a\",\"headers\":[" + twoLarge + "]},\"response\":{\"status\":200}}"), TestContext.Current.CancellationToken).AsTask());
        Assert.Equal(RecordingBound.ValueCharacters, refusal.Bound);
    }

    [Fact]
    public async Task AScalarWhereAnObjectIsExpectedGivesNoCall()
    {
        var recording = await reader.RecordingAsync(Har(
            "1",
            "{\"request\":3,\"response\":[1]}",
            "{\"request\":{\"method\":{\"a\":1},\"url\":\"http://api.local/a\",\"headers\":3,"
                + "\"postData\":2},\"response\":{\"status\":\"200\",\"content\":3}}"), TestContext.Current.CancellationToken);

        Assert.Equal(3, recording.Ignored.Count);
    }

    [Theory]
    [InlineData("Https://API.Local:8443/x?b=1", "api.local /x ?b=1")]
    [InlineData("http://api.local", "api.local /")]
    [InlineData("http://api.local/a?", "api.local /a ?")]
    [InlineData("ftp://api.local/a", null)]
    [InlineData("/a", null)]
    [InlineData("not a url", null)]
    public async Task AnAbsoluteHttpUrlGivesTheHostPathAndQueryOfTheCall(string url, string? call)
    {
        var recording = await reader.RecordingAsync(Har(Entry("get", url, 200)), TestContext.Current.CancellationToken);

        Assert.Equal(call, recording.Calls.Select(found => found.Host.Value + " " + found.Exchange.Request.Line.Target.Path
            + (found.Exchange.Request.Line.Target.Query is { } query ? " ?" + query : "")).SingleOrDefault());
        Assert.All(recording.Calls, found => Assert.Equal("GET", found.Exchange.Request.Line.Method.Value));
    }

    [Theory]
    [InlineData("eyJhIjoxfQ==", "{\"a\":1}")]
    [InlineData("YWJj\\r\\nZGVm", "abcdef")]
    [InlineData("not base64", null)]
    public async Task ABase64BodyIsDecodedLineBreaksIgnored(string encoded, string? body) =>
        Assert.Equal(body, (await reader.RecordingAsync(Har(Base64Entry(encoded)), TestContext.Current.CancellationToken)).Calls[0].Exchange.Response.Message.Body?.Content);

    [Fact]
    public async Task AFileWithAUtf8ByteOrderMarkIsRead() =>
        Assert.Single((await reader.RecordingAsync((byte[])[0xEF, 0xBB, 0xBF, .. Har(Entry("GET", "http://api.local/a", 200))], TestContext.Current.CancellationToken)).Calls);

    private static string Entry(string method, string url, int status) =>
        "{\"request\":{\"method\":\"" + method + "\",\"url\":\"" + url + "\",\"headers\":[{\"name\":"
        + "\":authority\",\"value\":\"api.local\"}],\"postData\":{\"text\":\"\"}},"
        + "\"response\":{\"status\":" + status + ",\"headers\":[],\"content\":{\"text\":\"\"}}}";

    private static string Base64Entry(string encoded) =>
        "{\"request\":{\"method\":\"GET\",\"url\":\"http://api.local/a\",\"headers\":[]},"
        + "\"response\":{\"status\":200,\"headers\":[],\"content\":{\"encoding\":\"base64\",\"text\":\"" + encoded + "\"}}}";

    private static byte[] Har(params string[] entries) => Bytes("{\"log\":{\"entries\":[" + string.Join(",", entries) + "]}}");

    private static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text);

    private static byte[] Reference(string file) =>
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "HarImport", "reference", "pastry-session-har", file));
}
