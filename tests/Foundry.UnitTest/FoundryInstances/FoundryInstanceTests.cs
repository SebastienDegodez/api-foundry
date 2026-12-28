using System.Net;
using System.Net.Sockets;
using System.Text;
using Foundry.Toolkit.Addresses;
using Foundry.Toolkit.FoundryInstances;
using Foundry.Toolkit.JsonTrees;
using Foundry.Toolkit.Messages;

namespace Foundry.UnitTest.FoundryInstances;

/// <summary>The HTTP client of a Foundry instance, against a loopback listener that records what it receives.</summary>
public sealed class FoundryInstanceTests
{
    [Fact]
    public void A_request_carries_the_language_the_token_and_the_team_space_and_encodes_the_proposal()
    {
        using var server = new Recorder(200, "{\"status\":\"OPEN\"}");
        using var instance = FoundryInstance.At(server.Address, "tok", "team a", "fr");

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
        using var instance = FoundryInstance.At(server.Address, "tok", "team a", "fr");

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
        using var instance = FoundryInstance.At(server.Address, null, null, "en");

        await instance.DecideAsync("p-1", "accept", [new("item", "3"), new("note", "ok \"é\"")], CancellationToken.None);

        var seen = server.Seen.Single();
        Assert.Equal("POST /api/proposals/p-1/items/accept", seen.Line);
        Assert.Equal("{\"item\":\"3\",\"note\":\"ok \\\"é\\\"\"}", seen.Body);
    }

    [Fact]
    public async Task An_async_refusal_is_a_FoundryRefusedException_with_its_reason()
    {
        using var server = new Recorder(409, "{\"reason\":\"closed\",\"detail\":\"done\"}");
        using var instance = FoundryInstance.At(server.Address, null, null, "en");

        var refused = await Assert.ThrowsAsync<FoundryRefusedException>(() => instance.ApproveAsync("p-1", CancellationToken.None));

        Assert.Equal(409, refused.Status);
    }

    [Fact]
    public void A_decision_is_posted_as_a_json_object()
    {
        using var server = new Recorder(200, "{}");
        using var instance = FoundryInstance.At(server.Address, null, null, "en");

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
        using var server = new Recorder(200, "{}");
        using var instance = FoundryInstance.At(server.Address, null, null, "en");

        instance.TrafficWorkflows(Pets, "X-Trace");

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
        using var instance = FoundryInstance.At(server.Address, null, null, "fr");

        var refusal = Assert.Throws<FoundryRefusedException>(() => instance.Approve("p-1"));

        Assert.Equal(409, refusal.Status);
        Assert.Equal("ProposalAlreadyApproved", refusal.Reason);
        Assert.Equal("Déjà approuvée", refusal.Message);
    }

    [Fact]
    public void A_redirect_is_a_refusal_and_is_not_followed()
    {
        using var server = new Recorder(302, string.Empty);
        using var instance = FoundryInstance.At(server.Address, null, null, "en");

        Assert.Equal(302, Assert.Throws<FoundryRefusedException>(() => instance.Proposal("p-1")).Status);
        Assert.Single(server.Seen);
    }

    [Fact]
    public void An_address_nobody_listens_to_is_unreachable()
    {
        var port = Free();
        using var instance = FoundryInstance.At("http://127.0.0.1:" + port, null, null, "en");

        Assert.Throws<FoundryUnreachableException>(() => instance.Proposal("p-1"));
    }

    [Theory]
    [InlineData("http://foundry.example.com")]
    [InlineData("ftp://localhost")]
    public void A_token_is_never_sent_over_plain_http_outside_the_loopback(string address) =>
        Assert.Throws<ArgumentException>(() => FoundryInstance.At(address, "tok", null, "en"));

    [Fact]
    public void A_token_with_a_control_character_is_refused_and_never_shown()
    {
        var refusal = Assert.Throws<FoundryHeaderRefusedException>(() => FoundryInstance.At("https://foundry.example.com/", "a\r\nX-Evil: 1", null, "en"));

        Assert.DoesNotContain("Evil", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_team_space_with_a_control_character_is_refused_and_never_shown()
    {
        var refusal = Assert.Throws<FoundryHeaderRefusedException>(() => FoundryInstance.At("https://foundry.example.com/", null, "t\r\nX-Evil: 2", "en"));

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
        Assert.Throws<FoundryHeaderRefusedException>(() => FoundryInstance.At("https://foundry.example.com/", token, null, "en"));

    [Fact]
    public void A_tab_a_latin1_letter_and_U0085_are_sent_as_Latin1_like_Java()
    {
        using var server = new Recorder(200, "{}");
        using var instance = FoundryInstance.At(server.Address, "a\tb", "t\u00E9", "en");

        instance.Proposal("p-1");
        Assert.NotNull(FoundryInstance.At(server.Address, "a\u0085b", null, "en"));

        var seen = server.Seen.Single();
        Assert.Equal("Bearer a\tb", seen.Headers["Authorization"]);
        Assert.Equal("t\u00E9", seen.Headers["Foundry-Team-Space"]);
    }

    [Fact]
    public void A_token_goes_over_https()
    {
        using var instance = FoundryInstance.At("https://foundry.example.com/", "tok", null, "en");

        Assert.NotNull(instance);
    }

    [Fact]
    public void An_address_that_is_not_http_is_refused_even_without_a_token() =>
        Assert.Throws<ArgumentException>(() => FoundryInstance.At("not an address", null, null, "en"));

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

    [Theory]
    [InlineData("Proposal", "GET /api/proposals/p-1")]
    [InlineData("Decide", "POST /api/proposals/p-1/items/accept")]
    [InlineData("Approve", "POST /api/proposals/p-1/approval")]
    [InlineData("Archive", "GET /api/proposals/p-1/archive")]
    [InlineData("Preview", "GET /api/proposals/p-1/preview")]
    [InlineData("Checks", "GET /api/proposals/p-1/checks")]
    [InlineData("AutomaticMerge", "GET /api/proposals/p-1/automatic-merge")]
    [InlineData("Description", "GET /api/proposals/p-1/pull-request-description")]
    [InlineData("Describe", "PUT /api/proposals/p-1/pull-request-description")]
    [InlineData("OpenPullRequest", "POST /api/proposals/p-1/pull-request")]
    [InlineData("ImportHar", "POST /api/traffic/har")]
    [InlineData("Divergences", "GET /api/traffic/divergences")]
    [InlineData("TrafficWorkflows", "POST /api/workflows/traffic")]
    [InlineData("TrafficWorkflowFile", "POST /api/workflows/traffic/file")]
    [InlineData("ArazzoExamples", "POST /api/workflows/arazzo-examples")]
    [InlineData("Correction", "GET /api/audits/correction?contract=pets.yaml")]
    [InlineData("OpenCorrection", "POST /api/audits/correction/pull-request?contract=pets.yaml&digest=d1")]
    public async Task Each_async_exchange_sends_its_request_line_with_the_token_and_the_team_space(string operation, string line)
    {
        using var server = new Recorder(200, "{}");
        using var instance = FoundryInstance.At(server.Address, "tok", "team a", "fr");

        await Exchange(instance, operation, TestContext.Current.CancellationToken);

        var seen = server.Seen.Single();
        Assert.Equal(line, seen.Line);
        Assert.Equal("fr", seen.Headers["Accept-Language"]);
        Assert.Equal("Bearer tok", seen.Headers["Authorization"]);
        Assert.Equal("team a", seen.Headers["Foundry-Team-Space"]);
    }

    [Theory]
    [InlineData("Decide", "{\"item\":\"3\"}")]
    [InlineData("Describe", "{\"title\":\"T\",\"body\":\"B\"}")]
    [InlineData("OpenPullRequest", "{\"forge\":\"github\",\"repository\":\"o/r\",\"base\":\"main\"}")]
    [InlineData("ImportHar", "{\"log\":{}}")]
    public async Task Each_async_JSON_exchange_sends_its_body_as_JSON(string operation, string body)
    {
        using var server = new Recorder(200, "{}");
        using var instance = FoundryInstance.At(server.Address, null, null, "en");

        await Exchange(instance, operation, TestContext.Current.CancellationToken);

        var seen = server.Seen.Single();
        Assert.Equal(body, seen.Body);
        Assert.Equal("application/json", seen.Headers["Content-Type"]);
    }

    [Fact]
    public async Task The_async_workflow_requests_are_multipart_bodies_with_the_contract_and_its_inputs()
    {
        using var server = new Recorder(200, "{}");
        using var instance = FoundryInstance.At(server.Address, null, null, "en");

        await instance.TrafficWorkflowsAsync(Pets, "X-Trace", TestContext.Current.CancellationToken);
        await instance.ArazzoExamplesAsync(Pets, Arazzo, TestContext.Current.CancellationToken);

        var (traffic, arazzo) = (server.Seen[0], server.Seen[1]);
        Assert.StartsWith("multipart/form-data; boundary=", traffic.Headers["Content-Type"], StringComparison.Ordinal);
        Assert.Contains("name=\"contract\"; filename=\"pets.yaml\"", traffic.Body, StringComparison.Ordinal);
        Assert.Contains("openapi: 3.0.0", traffic.Body, StringComparison.Ordinal);
        Assert.Contains("name=\"header\"\r\n\r\nX-Trace", traffic.Body, StringComparison.Ordinal);
        Assert.Contains("name=\"traceFallback\"\r\n\r\ntrue", traffic.Body, StringComparison.Ordinal);
        Assert.StartsWith("multipart/form-data; boundary=", arazzo.Headers["Content-Type"], StringComparison.Ordinal);
        Assert.Contains("name=\"arazzo\"; filename=\"arazzo.yaml\"", arazzo.Body, StringComparison.Ordinal);
        Assert.Contains("arazzo: 1.0.1", arazzo.Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_async_workflow_file_is_sent_with_the_workflow_and_previewed_parts_and_answers_its_text()
    {
        using var server = new Recorder(200, "openapi: 3.0.0\n");
        using var instance = FoundryInstance.At(server.Address, null, null, "en");

        var text = await instance.TrafficWorkflowFileAsync(Pets, "X-Trace", "wf-1", "prev-1", TestContext.Current.CancellationToken);

        Assert.Equal("openapi: 3.0.0\n", text);
        var seen = server.Seen.Single();
        Assert.Contains("name=\"workflow\"\r\n\r\nwf-1", seen.Body, StringComparison.Ordinal);
        Assert.Contains("name=\"previewed\"\r\n\r\nprev-1", seen.Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_async_archive_answers_the_bytes_of_the_archive()
    {
        using var server = new Recorder(200, "PK-archive");
        using var instance = FoundryInstance.At(server.Address, null, null, "en");

        var archive = await instance.ArchiveAsync("p-1", TestContext.Current.CancellationToken);

        Assert.Equal(Encoding.UTF8.GetBytes("PK-archive"), archive);
        Assert.Equal("application/zip, application/json", server.Seen.Single().Headers["Accept"]);
    }

    [Fact]
    public async Task The_async_description_answers_the_JSON_of_the_proposal_description()
    {
        using var server = new Recorder(200, "{\"title\":\"Add pets\"}");
        using var instance = FoundryInstance.At(server.Address, null, null, "en");

        var description = await instance.DescriptionAsync("p-1", TestContext.Current.CancellationToken);

        Assert.Equal("Add pets", description.Path("title").AsText());
    }

    [Fact]
    public async Task The_async_read_of_a_page_instead_of_JSON_answers_no_tree()
    {
        using var server = new Recorder(200, "<html>");
        using var instance = FoundryInstance.At(server.Address, null, null, "en");

        var preview = await instance.PreviewAsync("p-1", TestContext.Current.CancellationToken);

        Assert.True(preview.IsEmpty);
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task An_async_exchange_answered_outside_2xx_is_a_refusal_with_its_reason_and_detail(string operation)
    {
        using var server = new Recorder(409, "{\"reason\":\"closed\",\"detail\":\"done\"}");
        using var instance = FoundryInstance.At(server.Address, null, null, "en");

        var refusal = await Assert.ThrowsAsync<FoundryRefusedException>(() => Exchange(instance, operation, TestContext.Current.CancellationToken));

        Assert.Equal(409, refusal.Status);
        Assert.Equal("closed", refusal.Reason);
        Assert.Equal("done", refusal.Message);
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task An_async_exchange_with_no_answer_is_unreachable(string operation)
    {
        using var instance = FoundryInstance.At("http://127.0.0.1:" + Free(), null, null, "en");

        await Assert.ThrowsAsync<FoundryUnreachableException>(() => Exchange(instance, operation, TestContext.Current.CancellationToken));
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task A_cancelled_async_exchange_is_a_cancellation_and_not_an_unreachable_instance(string operation)
    {
        using var server = new Recorder(200, "{}");
        using var instance = FoundryInstance.At(server.Address, null, null, "en");
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Exchange(instance, operation, cancelled.Token));
    }

    public static TheoryData<string> Operations()
    {
        var data = new TheoryData<string>();
        foreach (var operation in new[]
        {
            "Proposal", "Decide", "Approve", "Archive", "Preview", "Checks", "AutomaticMerge", "Description", "Describe",
            "OpenPullRequest", "ImportHar", "Divergences", "TrafficWorkflows", "TrafficWorkflowFile", "ArazzoExamples",
            "Correction", "OpenCorrection",
        })
        {
            data.Add(operation);
        }
        return data;
    }

    /// <summary>Runs the asynchronous exchange of this name with the arguments the sync tests use.</summary>
    private static Task Exchange(FoundryInstance instance, string operation, CancellationToken cancellation) => operation switch
    {
        "Proposal" => instance.ProposalAsync("p-1", cancellation),
        "Decide" => instance.DecideAsync("p-1", "accept", [new("item", "3")], cancellation),
        "Approve" => instance.ApproveAsync("p-1", cancellation),
        "Archive" => instance.ArchiveAsync("p-1", cancellation),
        "Preview" => instance.PreviewAsync("p-1", cancellation),
        "Checks" => instance.ChecksAsync("p-1", cancellation),
        "AutomaticMerge" => instance.AutomaticMergeAsync("p-1", cancellation),
        "Description" => instance.DescriptionAsync("p-1", cancellation),
        "Describe" => instance.DescribeAsync("p-1", "T", "B", cancellation),
        "OpenPullRequest" => instance.OpenPullRequestAsync("p-1", "github", "o/r", "main", cancellation),
        "ImportHar" => instance.ImportHarAsync("{\"log\":{}}"u8.ToArray(), cancellation),
        "Divergences" => instance.DivergencesAsync(cancellation),
        "TrafficWorkflows" => instance.TrafficWorkflowsAsync(Pets, "X-Trace", cancellation),
        "TrafficWorkflowFile" => instance.TrafficWorkflowFileAsync(Pets, "X-Trace", "wf-1", "prev-1", cancellation),
        "ArazzoExamples" => instance.ArazzoExamplesAsync(Pets, Arazzo, cancellation),
        "Correction" => instance.CorrectionAsync("pets.yaml", cancellation),
        "OpenCorrection" => instance.OpenCorrectionAsync("pets.yaml", "d1", cancellation),
        _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, "No such exchange"),
    };

    private static readonly SentFile Pets = new("pets.yaml", "openapi: 3.0.0"u8.ToArray());

    private static readonly SentFile Arazzo = new("arazzo.yaml", "arazzo: 1.0.1"u8.ToArray());

    private static int Free()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        return ((IPEndPoint)probe.LocalEndpoint).Port;
    }

    private sealed record Seen(string Line, Dictionary<string, string> Headers, string Body);

    private sealed class Recorder : IDisposable
    {
        private readonly HttpListener listener;
        private readonly Task loop;

        public Recorder(int status, string body)
        {
            (listener, Address) = Listening();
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

        /// <summary>A listener on a free port: another test may take the port between its choice and the start, then another one is tried.</summary>
        private static (HttpListener Listener, string Address) Listening()
        {
            for (var attempt = 1; ; attempt++)
            {
                var address = "http://127.0.0.1:" + Free();
                var started = new HttpListener();
                started.Prefixes.Add(address + "/");
                try
                {
                    started.Start();
                    return (started, address);
                }
                catch (HttpListenerException) when (attempt < 10)
                {
                    started.Close();
                }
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
