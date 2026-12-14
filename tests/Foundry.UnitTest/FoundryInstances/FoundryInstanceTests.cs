using System.Net;
using System.Net.Sockets;
using System.Text;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.JsonTrees;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Microcks;

namespace Foundry.UnitTest.FoundryInstances;

/// <summary>The HTTP client of a Foundry instance, against a loopback listener that records what it receives.</summary>
public sealed class FoundryInstanceTests : IDisposable
{
    private readonly string work = Directory.CreateTempSubdirectory("foundry-instance-").FullName;

    public void Dispose() => Directory.Delete(work, true);

    [Fact]
    public void A_request_carries_the_language_the_token_and_the_team_space_and_encodes_the_proposal()
    {
        using var server = new Recorder(200, "{\"status\":\"OPEN\"}");
        using var instance = FoundryInstance.At(server.Address, "tok", "team a", "fr", new CommandFiles(work));

        var proposal = instance.Proposal("p 1/é");

        Assert.Equal("OPEN", proposal.Path("status").AsText());
        var seen = server.Seen.Single();
        Assert.Equal("GET /api/proposals/p%201%2F%C3%A9", seen.Line);
        Assert.Equal("fr", seen.Headers["Accept-Language"]);
        Assert.Equal("Bearer tok", seen.Headers["Authorization"]);
        Assert.Equal("team a", seen.Headers["Foundry-Team-Space"]);
    }

    [Fact]
    public async Task The_async_request_carries_the_language_the_token_and_the_team_space_and_encodes_the_proposal()
    {
        using var server = new Recorder(200, "{\"status\":\"OPEN\"}");
        using var instance = FoundryInstance.At(server.Address, "tok", "team a", "fr", new CommandFiles(work));

        var proposal = await instance.ProposalAsync("p 1/é", CancellationToken.None);

        Assert.Equal("OPEN", proposal.Path("status").AsText());
        var seen = server.Seen.Single();
        Assert.Equal("GET /api/proposals/p%201%2F%C3%A9", seen.Line);
        Assert.Equal("fr", seen.Headers["Accept-Language"]);
        Assert.Equal("Bearer tok", seen.Headers["Authorization"]);
        Assert.Equal("team a", seen.Headers["Foundry-Team-Space"]);
    }

    [Fact]
    public async Task An_async_decision_is_posted_as_a_json_object()
    {
        using var server = new Recorder(200, "{}");
        using var instance = FoundryInstance.At(server.Address, null, null, "en", new CommandFiles(work));

        await instance.DecideAsync("p-1", "accept", [new("item", "3"), new("note", "ok \"é\"")], CancellationToken.None);

        var seen = server.Seen.Single();
        Assert.Equal("POST /api/proposals/p-1/items/accept", seen.Line);
        Assert.Equal("{\"item\":\"3\",\"note\":\"ok \\\"é\\\"\"}", seen.Body);
    }

    [Fact]
    public async Task An_async_refusal_is_a_FoundryRefusedException_with_its_reason()
    {
        using var server = new Recorder(409, "{\"reason\":\"closed\",\"detail\":\"done\"}");
        using var instance = FoundryInstance.At(server.Address, null, null, "en", new CommandFiles(work));

        var refused = await Assert.ThrowsAsync<FoundryRefusedException>(() => instance.ApproveAsync("p-1", CancellationToken.None));

        Assert.Equal(409, refused.Status);
    }

    [Fact]
    public void A_decision_is_posted_as_a_json_object()
    {
        using var server = new Recorder(200, "{}");
        using var instance = FoundryInstance.At(server.Address, null, null, "en", new CommandFiles(work));

        instance.Decide("p-1", "accept", [new("item", "3"), new("note", "ok \"é\"")]);

        var seen = server.Seen.Single();
        Assert.Equal("POST /api/proposals/p-1/items/accept", seen.Line);
        Assert.Equal("{\"item\":\"3\",\"note\":\"ok \\\"é\\\"\"}", seen.Body);
        Assert.False(seen.Headers.ContainsKey("Authorization"));
        Assert.False(seen.Headers.ContainsKey("Foundry-Team-Space"));
    }

    [Fact]
    public void A_workflow_request_is_a_multipart_body_with_the_contract_file()
    {
        File.WriteAllText(Path.Combine(work, "pets.yaml"), "openapi: 3.0.0");
        using var server = new Recorder(200, "{}");
        using var instance = FoundryInstance.At(server.Address, null, null, "en", new CommandFiles(work));

        instance.TrafficWorkflows("pets.yaml", "X-Trace");

        var seen = server.Seen.Single();
        Assert.StartsWith("multipart/form-data; boundary=", seen.Headers["Content-Type"], StringComparison.Ordinal);
        Assert.Contains("name=\"contract\"; filename=\"pets.yaml\"", seen.Body, StringComparison.Ordinal);
        Assert.Contains("openapi: 3.0.0", seen.Body, StringComparison.Ordinal);
        Assert.Contains("name=\"header\"\r\n\r\nX-Trace", seen.Body, StringComparison.Ordinal);
        Assert.Contains("name=\"traceFallback\"\r\n\r\ntrue", seen.Body, StringComparison.Ordinal);
    }

    [Fact]
    public void An_answer_outside_2xx_is_a_refusal_with_the_reason_and_the_detail_of_its_problem()
    {
        using var server = new Recorder(409, "{\"title\":\"Conflict\",\"status\":409,\"detail\":\"Déjà approuvée\",\"reason\":\"ProposalAlreadyApproved\",\"parameters\":[\"p-1\"]}");
        using var instance = FoundryInstance.At(server.Address, null, null, "fr", new CommandFiles(work));

        var refusal = Assert.Throws<FoundryRefusedException>(() => instance.Approve("p-1"));

        Assert.Equal(409, refusal.Status);
        Assert.Equal("ProposalAlreadyApproved", refusal.Reason);
        Assert.Equal("Déjà approuvée", refusal.Message);
    }

    [Fact]
    public void A_redirect_is_a_refusal_and_is_not_followed()
    {
        using var server = new Recorder(302, string.Empty);
        using var instance = FoundryInstance.At(server.Address, null, null, "en", new CommandFiles(work));

        Assert.Equal(302, Assert.Throws<FoundryRefusedException>(() => instance.Proposal("p-1")).Status);
        Assert.Single(server.Seen);
    }

    [Fact]
    public void An_address_nobody_listens_to_is_unreachable()
    {
        var port = Free();
        using var instance = FoundryInstance.At("http://127.0.0.1:" + port, null, null, "en", new CommandFiles(work));

        Assert.Throws<FoundryUnreachableException>(() => instance.Proposal("p-1"));
    }

    [Theory]
    [InlineData("http://foundry.example.com")]
    [InlineData("ftp://localhost")]
    public void A_token_is_never_sent_over_plain_http_outside_the_loopback(string address) =>
        Assert.Throws<ArgumentException>(() => FoundryInstance.At(address, "tok", null, "en", new CommandFiles(work)));

    [Fact]
    public void A_token_with_a_control_character_is_refused_and_never_shown()
    {
        var refusal = Assert.Throws<FoundryHeaderRefusedException>(() => FoundryInstance.At("https://foundry.example.com/", "a\r\nX-Evil: 1", null, "en", new CommandFiles(work)));

        Assert.DoesNotContain("Evil", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_team_space_with_a_control_character_is_refused_and_never_shown()
    {
        var refusal = Assert.Throws<FoundryHeaderRefusedException>(() => FoundryInstance.At("https://foundry.example.com/", null, "t\r\nX-Evil: 2", "en", new CommandFiles(work)));

        Assert.DoesNotContain("Evil", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_required_message_the_bundle_lacks_is_refused_where_a_plain_one_echoes_its_key()
    {
        var bundle = MessageBundle.ForCommandLine(Foundry.Domain.SharedKernel.Language.English);

        Assert.Equal("nope.nothing", bundle.Text("nope.nothing"));
        Assert.Throws<MissingMessageException>(() => bundle.Required("nope.nothing"));
        Assert.NotEqual("check.line", bundle.Required("check.line", "a", "b"));
    }

    [Fact]
    public void A_number_is_grouped_by_the_language_of_any_bundle()
    {
        Assert.Equal("1,234", MessagePattern.Format("{0}", [1234], ","));
        Assert.Equal("1\u202F234", MessagePattern.Format("{0}", [1234], "\u202F"));
        Assert.Equal("1234", MessagePattern.Format("{0,number,#}", [1234], "\u202F"));
    }

    [Theory]
    [InlineData("a\u007Fb")]
    [InlineData("a\u0100b")]
    [InlineData("a\u20ACb")]
    public void A_token_that_is_no_HTTP_token_is_refused(string token) =>
        Assert.Throws<FoundryHeaderRefusedException>(() => FoundryInstance.At("https://foundry.example.com/", token, null, "en", new CommandFiles(work)));

    [Fact]
    public void A_tab_a_latin1_letter_and_U0085_are_sent_as_Latin1_like_Java()
    {
        using var server = new Recorder(200, "{}");
        using var instance = FoundryInstance.At(server.Address, "a\tb", "t\u00E9", "en", new CommandFiles(work));

        instance.Proposal("p-1");
        Assert.NotNull(FoundryInstance.At(server.Address, "a\u0085b", null, "en", new CommandFiles(work)));

        var seen = server.Seen.Single();
        Assert.Equal("Bearer a\tb", seen.Headers["Authorization"]);
        Assert.Equal("t\u00E9", seen.Headers["Foundry-Team-Space"]);
    }

    [Fact]
    public void A_token_goes_over_https()
    {
        using var instance = FoundryInstance.At("https://foundry.example.com/", "tok", null, "en", new CommandFiles(work));

        Assert.NotNull(instance);
    }

    [Fact]
    public void An_address_that_is_not_http_is_refused_even_without_a_token() =>
        Assert.Throws<ArgumentException>(() => FoundryInstance.At("not an address", null, null, "en", new CommandFiles(work)));

    [Fact]
    public void Files_are_read_and_written_where_the_person_said()
    {
        var files = new CommandFiles(work);
        files.WriteBytes("out.bin", [1, 2, 3]);

        Assert.Equal(new byte[] { 1, 2, 3 }, files.ReadBytes("out.bin"));
        Assert.Throws<FileRefusedException>(() => files.ReadText("missing.txt"));
    }

    [Fact]
    public void A_file_that_is_not_utf8_is_refused_as_text()
    {
        File.WriteAllBytes(Path.Combine(work, "bad.txt"), [0xC3, 0x28]);

        Assert.Throws<FileRefusedException>(() => new CommandFiles(work).ReadText("bad.txt"));
    }

    [Theory]
    [InlineData("a/b.yaml", true)]
    [InlineData("../b.yaml", false)]
    [InlineData("a/../../b.yaml", false)]
    [InlineData(".", false)]
    public void A_file_name_that_leaves_the_directory_has_no_place(string file, bool inside) =>
        Assert.Equal(inside, new CommandFiles(work).Under(null, file) is not null);

    [Theory]
    [InlineData("a/b/c.yaml", "c.yaml")]
    [InlineData("c.yaml", "c.yaml")]
    [InlineData("/", "null")]
    public void The_file_name_is_the_last_segment(string file, string expected) => Assert.Equal(expected, CommandFiles.FileName(file));

    [Theory]
    [InlineData("http://localhost:8080/x", "http", "localhost")]
    [InlineData("https://f.example.com", "https", "f.example.com")]
    public void The_parts_of_an_http_address_are_its_scheme_and_host(string address, string scheme, string host) =>
        Assert.Equal((scheme, host), HttpAddresses.Parts(address));

    [Theory]
    [InlineData("ftp://x")]
    [InlineData("localhost")]
    [InlineData("http://")]
    public void An_address_that_is_not_absolute_http_has_no_parts(string address) => Assert.Null(HttpAddresses.Parts(address));

    [Fact]
    public void A_number_is_grouped_by_the_language_and_not_by_the_hash_format()
    {
        Assert.Equal("1,234,567", MessagePattern.Format("{0}", [1234567]));
        Assert.Equal("1 234 567", MessagePattern.Format("{0}", [1234567], " "));
        Assert.Equal("1234567", MessagePattern.Format("{0,number,#}", [1234567]));
    }

    [Fact]
    public void A_json_tree_reads_numbers_texts_and_booleans_leniently()
    {
        var tree = JsonTree.Read("{\"a\":\"x\",\"n\":\"12\",\"l\":[1,2],\"o\":{}}");

        Assert.True(tree.Path("a").IsTextual);
        Assert.False(tree.Path("l").IsTextual);
        Assert.Equal(12, tree.Path("n").AsInt(0));
        Assert.Equal(7, tree.Path("a").AsInt(7));
        Assert.Equal(2, tree.Path("l").Count);
        Assert.True(tree.Path("o").IsEmpty);
        Assert.True(tree.Path("missing").IsEmpty);
        Assert.False(tree.Path("l").IsEmpty);
    }

    private static int Free()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        return ((IPEndPoint)probe.LocalEndpoint).Port;
    }

    private sealed record Seen(string Line, Dictionary<string, string> Headers, string Body);

    private sealed class Recorder : IDisposable
    {
        private readonly HttpListener listener = new();
        private readonly Task loop;

        public Recorder(int status, string body)
        {
            var port = Free();
            Address = "http://127.0.0.1:" + port;
            listener.Prefixes.Add(Address + "/");
            listener.Start();
            loop = Task.Run(() => Serve(status, body));
        }

        public string Address { get; }

        public List<Seen> Seen { get; } = [];

        public void Dispose()
        {
            listener.Close();
            try
            {
                loop.Wait(TimeSpan.FromSeconds(5));
            }
            catch (AggregateException)
            {
            }
        }

        private void Serve(int status, string body)
        {
            while (listener.IsListening)
            {
                HttpListenerContext context;
                try
                {
                    context = listener.GetContext();
                }
                catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException or InvalidOperationException)
                {
                    return;
                }
                var request = context.Request;
                using var reader = new StreamReader(request.InputStream, Encoding.UTF8);
                var headers = request.Headers.AllKeys.ToDictionary(key => key!, key => request.Headers[key]!, StringComparer.OrdinalIgnoreCase);
                lock (Seen)
                {
                    Seen.Add(new Seen(request.HttpMethod + " " + request.RawUrl, headers, reader.ReadToEnd()));
                }
                context.Response.StatusCode = status;
                if (status == 302)
                {
                    context.Response.RedirectLocation = Address + "/elsewhere";
                }
                var bytes = Encoding.UTF8.GetBytes(body);
                context.Response.ContentType = "application/json";
                context.Response.OutputStream.Write(bytes);
                context.Response.Close();
            }
        }
    }
}
