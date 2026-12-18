using System.Net;
using System.Net.Sockets;
using System.Text;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Ai;
using Foundry.Infrastructure.Design;

namespace Foundry.AotCheck;

/// <summary>
/// The production AI adapters, natively (EP-014-S03): the OpenAI-compatible engine over HTTP against a local listener
/// (source-written JSON, the answer read as a bounded JSON document), Copilot CLI as a process of a script, the usage
/// journal (source-generated JSON, file locks) and the AI outputs store (source-generated JSON, file locks, atomic move).
/// </summary>
internal static class AiAdapterChecks
{
    private const string Model = "gpt-4o-mini";
    private const string PriceAnswer = "12.50";
    private static readonly AiProvider OpenAi = new("openai");
    private static readonly ValueList<AskedField> Price = [new AskedField("POST /pastry", "request.body.price", "price", "{\"type\":\"number\"}")];

    public static async Task Run()
    {
        await OpenAiEngine();
        await CopilotEngine();
        await Journal();
        await Outputs();
    }

    private static async Task OpenAiEngine()
    {
        var port = FreePort();
        using var listener = new HttpListener();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/v1/");
        listener.Start();
        var served = Task.Run(async () =>
        {
            var context = await listener.GetContextAsync();
            using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
            var body = await reader.ReadToEndAsync();
            Assert.That(context.Request.Url!.AbsolutePath == "/v1/chat/completions" && body.Contains("\"model\":\"gpt-4o-mini\"", StringComparison.Ordinal), "unexpected request: " + body);
            var completion = """{"model":"gpt-4o-mini","choices":[{"message":{"role":"assistant","content":"Here: {\"1\": 12.50}"}}]}"""u8.ToArray();
            context.Response.ContentType = "application/json";
            await context.Response.OutputStream.WriteAsync(completion);
            context.Response.Close();
        });

        using var engine = new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri($"http://127.0.0.1:{port}/v1"), Model, null, TimeSpan.FromSeconds(10), 1), EnabledSpaces.Every());
        var answer = await engine.FillAsync(new AiQuestion(OpenAi, Price), CheckToken.Token);
        await served;
        Assert.That(answer is { Model: Model } && answer.Replies.Single() == new AiReply(PriceAnswer, null), "the OpenAI-compatible answer was not read");
    }

    private static async Task CopilotEngine()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var folder = Directory.CreateTempSubdirectory("foundry-copilot-aot-").FullName;
        try
        {
            var script = Path.Combine(folder, "copilot");
            await File.WriteAllTextAsync(script, "#!/bin/sh\necho 'Sure:'\necho '{\"1\": 12.50}'\n");
#pragma warning disable CA1416 // Not Windows, checked above.
            File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
#pragma warning restore CA1416
            using var engine = new CopilotCliEngine(script, "gpt-4.1", TimeSpan.FromSeconds(10));
            var answer = await engine.FillAsync(new AiQuestion(new AiProvider("copilot-cli"), Price), CheckToken.Token);
            Assert.That(answer is { Model: "gpt-4.1" } && answer.Replies.Single() == new AiReply(PriceAnswer, null), "the Copilot CLI answer was not read");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static async Task Journal()
    {
        var directory = Directory.CreateTempSubdirectory("foundry-ai-journal-aot-").FullName;
        try
        {
            var journal = new FileAiUsageJournal(directory);
            var team = new TeamSpaceId("payments-team");
            var call = new AiCalled(OpenAi, Model, "gap-filling", "POST /pastry request.body.price (price)", new AiScore(1, 1));
            Assert.That(await journal.RecordAsync(team, call, CheckToken.Token), "the call was not kept");
            var read = new List<AiCallEntry>();
            Assert.That(await journal.ReadAsync(team, DateTimeOffset.MinValue, read.Add, CheckToken.Token) && read.Single().Call == call && (await journal.TeamSpacesAsync(CheckToken.Token)).Single() == team, "the call was not read back");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static async Task Outputs()
    {
        var directory = Directory.CreateTempSubdirectory("foundry-ai-outputs-aot-").FullName;
        try
        {
            var team = new TeamSpaceId("payments-team");
            var api = ApiIdentity.Of("API Pastry", "2.0");
            var outputs = new FileAiOutputs(directory);
            var operation = new AnsweredOperation(
                new OperationPrint(new OperationKey("POST /pastry"), new string('a', 64)),
                new Dictionary<ValuePath, GapAnswer> { [new ValuePath("request.body.price")] = new(PriceAnswer, ValueOrigin.SuggestedBy(OpenAi, Model)) });
            await outputs.UpdateAsync(team, OpenAi, api, _ => new WrittenAiOutputs([operation]), CheckToken.Token);
            var read = (await outputs.WrittenAsync(team, OpenAi, api, CheckToken.Token)).Operations.Single();
            Assert.That(read.Print == operation.Print && read.Answers.Single().Value.Json == PriceAnswer, "the AI outputs were not read back");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static int FreePort()
    {
        using var socket = new TcpListener(IPAddress.Loopback, 0);
        socket.Start();
        return ((IPEndPoint)socket.LocalEndpoint).Port;
    }
}
