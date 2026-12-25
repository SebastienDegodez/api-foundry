using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Cli;
using Foundry.Domain.ClientGeneration;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.Messages;
using Foundry.Domain.SharedKernel;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// Decides for the refusals of <c>foundry migrate</c> made before anything is compiled (FR-505): the exit codes, the messages, the
/// document and its published schema, an answer that is not the portal's; and what a terminal is never sent.
/// </summary>
public sealed class MigrateCommandLineTests : IDisposable
{
    private const string Lock = "src/Generated/AcmeOrders/kiota-lock.json";

    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("checkout-");

    public void Dispose() => repository.Delete(recursive: true);

    [Fact]
    public async Task A_version_only_proposed_is_refused_until_it_is_merged()
    {
        WriteLock();
        using var portal = OrdersPortal.Serving(string.Empty, await OrdersPortal.ChangesTo(OrdersPortal.Contract("3.0.0"), VersionComparisonViewModel.Proposed));

        var refused = await RefusedAsync(1, portal.Address, "acme-orders", "--to", "3.0.0");

        Assert.Equal(("MigrationOnlyProposed", "acme-orders 3.0.0 is only proposed by a pull request: it may still change. Run the command again once it is merged."), refused);
    }

    [Theory]
    [InlineData("3.1.0", "MigrationNotCompared", "the portal keeps no comparison of acme-orders 2.4.1, the version of your client, with 3.1.0")]
    [InlineData("2.4.1", "ClientAlreadyAtVersion", "the client of acme-orders is already generated at the version 2.4.1")]
    public async Task A_version_the_portal_did_not_compare_with_the_one_of_the_client_is_refused(string version, string reason, string message)
    {
        WriteLock();
        using var portal = OrdersPortal.Serving(string.Empty, await OrdersPortal.ChangesTo(OrdersPortal.Contract("3.0.0")));

        var refused = await RefusedAsync(1, portal.Address, "acme-orders", "--to", version);

        Assert.Equal(reason, refused.Reason);
        Assert.StartsWith(message, refused.Message, StringComparison.Ordinal);
    }

    // The sign-in page of a proxy, another service, an older Foundry, a change without its verdict: never « nothing touched ».
    [Theory]
    [InlineData("<html>sign in</html>")]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("""{"comparisons":[{"currentVersion":"2.4.1","proposedVersion":"3.0.0"}]}""")]
    [InlineData("""{"comparisons":[{"currentVersion":"2.4.1","proposedVersion":"3.0.0","state":"merged","unavailable":false}]}""")]
    [InlineData("""{"comparisons":[{"currentVersion":"2.4.1","proposedVersion":"3.0.0","state":"merged","unavailable":false,"operations":[{"operation":"orders.get","key":"GET /orders/{orderId}","changes":[{"part":"200","location":["body","status"],"kind":"enum-value","value":"PENDING","sign":"removed"}]}]}]}""")]
    public async Task An_answer_that_is_not_the_page_of_changes_is_told_as_such(string answer)
    {
        WriteLock();
        using var other = OrdersPortal.Serving(string.Empty, answer);

        Assert.Equal("MigrationSourceUnreadable", (await RefusedAsync(1, other.Address, "acme-orders", "--to", "3.0.0")).Reason);
    }

    [Fact]
    public async Task A_contract_of_another_version_or_not_served_is_refused()
    {
        WriteLock();
        var changes = await OrdersPortal.ChangesTo(OrdersPortal.Contract("3.0.0"));
        using var older = OrdersPortal.Serving(OrdersPortal.Contract("2.4.1"), changes);
        using var without = new LocalAnswers(target => target.Contains("client-contract", StringComparison.Ordinal) ? (404, """{"reason":"ContractVersionNotServed","detail":"no"}""") : (200, changes));

        Assert.Equal("MigrationSourceUnreadable", (await RefusedAsync(1, older.Address, "acme-orders", "--to", "3.0.0")).Reason);
        Assert.Equal(("MigrationNotServed", "the catalogue does not serve the contract of acme-orders 3.0.0: the new client cannot be generated."), await RefusedAsync(1, without.Address, "acme-orders", "--to", "3.0.0"));
    }

    [Fact]
    public async Task Changes_the_portal_could_not_classify_are_refused()
    {
        WriteLock();
        using var portal = OrdersPortal.Serving(string.Empty, await OrdersPortal.ChangesTo("not a contract"));

        Assert.Equal("MigrationUnclassified", (await RefusedAsync(1, portal.Address, "acme-orders", "--to", "3.0.0")).Reason);
    }

    // What the repository holds is read first: nothing is asked of the portal.
    [Fact]
    public async Task A_client_of_another_Kiota_is_refused()
    {
        WriteLock("1.39.0");
        using var portal = OrdersPortal.Serving(string.Empty);

        var refused = await RefusedAsync(1, portal.Address, "acme-orders", "--to", "3.0.0");

        Assert.Equal("ClientLockOfOtherGenerator", refused.Reason);
        Assert.StartsWith("the client was generated by Kiota 1.39.0, Foundry pins Kiota ", refused.Message, StringComparison.Ordinal);
        Assert.Empty(portal.Requests);
    }

    // AC-01, AC-02 of the explained refusal: neither Kiota nor dotnet is in the PATH, and the refusal is the same: nothing was
    // asked of them, nor of the portal. Each file keeps its bytes and its date, and no file
    // or folder is added.
    [Theory]
    [InlineData("ledger-tools", "acme-orders", "acme-orders", "src/Generated/AcmeOrders/")]
    [InlineData("checkout-payments", "acme-orders", "acme-orders", "src/Generated/AcmeOrders/")]
    [InlineData("ledger-tools", "Order API", "'Order API'", "src/Generated/OrderAPI/")]
    public async Task A_repository_without_NET_code_generated_is_told_why_and_what_to_do(string held, string api, string typed, string folder)
    {
        Holds(held);
        var before = CheckoutRepository.Fingerprint(repository.FullName);
        using var portal = OrdersPortal.Serving(string.Empty);

        var french = await RefusedWithoutToolAsync(portal.Address, "fr_FR.UTF-8", api);
        var english = await RefusedWithoutToolAsync(portal.Address, "en_US.UTF-8", api);

        Assert.Equal(("ClientNotGenerated",
            $"aucun code .NET généré par foundry pour {api} dans ce dépôt : générez d'abord le code avec foundry client generate {typed} --lang csharp\n" +
            $"Cherché dans {folder}, depuis le dossier où vous lancez la commande : lancez-la à la racine du dépôt.\n" +
            "La migration compare du code déjà généré à une version antérieure. Sans verrou (kiota-lock.json), foundry client generate part de la version en vigueur : du code généré maintenant n'a rien à migrer vers elle."), french);
        Assert.Equal(("ClientNotGenerated",
            $"no .NET code generated by foundry for {api} in this repository: generate the code first with foundry client generate {typed} --lang csharp\n" +
            $"Looked for in {folder}, from the folder you run the command in: run it at the root of the repository.\n" +
            "The migration compares code already generated at an older version. Without a lock (kiota-lock.json), foundry client generate starts from the version in force: code generated now has nothing to migrate to it."), english);
        Assert.Empty(portal.Requests);
        Assert.Equal(before, CheckoutRepository.Fingerprint(repository.FullName));
    }

    // Q3: the same refusal, which adds that only the .NET migration exists, and that the command it gives aims at the folder of that client.
    [Fact]
    public async Task A_client_in_another_language_is_refused_alike_and_told_apart()
    {
        WriteLock(language: "Python");
        var before = CheckoutRepository.Fingerprint(repository.FullName);
        using var portal = OrdersPortal.Serving(string.Empty);

        var french = await RefusedWithoutToolAsync(portal.Address, "fr_FR.UTF-8", "acme-orders");
        var english = await RefusedWithoutToolAsync(portal.Address, "en_US.UTF-8", "acme-orders");

        Assert.Equal(("ClientNotGenerated",
            "aucun code .NET généré par foundry pour acme-orders dans ce dépôt : générez d'abord le code avec foundry client generate acme-orders --lang csharp\n" +
            "Le client présent dans src/Generated/AcmeOrders/ est en Python, et seule la migration .NET existe. La commande ci-dessus vise le même dossier et ne remplace pas ce client : déplacez-le d'abord."), french);
        Assert.Equal(("ClientNotGenerated",
            "no .NET code generated by foundry for acme-orders in this repository: generate the code first with foundry client generate acme-orders --lang csharp\n" +
            "The client in src/Generated/AcmeOrders/ is in Python, and only the .NET migration exists. The command above aims at the same folder and does not replace that client: move it away first."), english);
        Assert.Empty(portal.Requests);
        Assert.Equal(before, CheckoutRepository.Fingerprint(repository.FullName));
    }

    // The client foundry generated in another language has a folder of its own: it is named there, and the command given leaves it alone.
    [Theory]
    [InlineData("Python", "src/generated/acme_orders")]
    [InlineData("Java", "src/main/java/generated/acmeorders")]
    public async Task The_client_foundry_generated_in_another_language_is_named_in_its_own_folder(string language, string client)
    {
        WriteLock(language: language, client: client, contract: "acme-orders");
        var before = CheckoutRepository.Fingerprint(repository.FullName);
        using var portal = OrdersPortal.Serving(string.Empty);

        var french = await RefusedWithoutToolAsync(portal.Address, "fr_FR.UTF-8", "acme-orders");
        var english = await RefusedWithoutToolAsync(portal.Address, "en_US.UTF-8", "acme-orders");

        Assert.Equal(("ClientNotGenerated",
            "aucun code .NET généré par foundry pour acme-orders dans ce dépôt : générez d'abord le code avec foundry client generate acme-orders --lang csharp\n" +
            "Le client présent dans " + client + "/ est en " + language + ", et seule la migration .NET existe. La commande ci-dessus écrit le client .NET dans son propre dossier, et laisse celui-là tel quel."), french);
        Assert.Equal(("ClientNotGenerated",
            "no .NET code generated by foundry for acme-orders in this repository: generate the code first with foundry client generate acme-orders --lang csharp\n" +
            "The client in " + client + "/ is in " + language + ", and only the .NET migration exists. The command above writes the .NET client in a folder of its own, and leaves that one as it is."), english);
        Assert.Empty(portal.Requests);
        Assert.Equal(before, CheckoutRepository.Fingerprint(repository.FullName));
    }

    // What the third line of the refusal tells: once 3.0.0 is in force, the command it gives, without a lock, asks for no version
    // and writes the client of 3.0.0, which has nothing left to migrate to it.
    [Fact]
    public async Task A_client_first_generated_once_the_version_is_in_force_has_nothing_to_migrate_to_it()
    {
        Holds("ledger-tools");
        var target = OrdersPortal.Contract("3.0.0");
        using var portal = OrdersPortal.Serving(target, await OrdersPortal.ChangesTo(target));

        var generated = await CliRun.In(repository.FullName, ClientGenerateTests.Variables(portal.Address, ClientGenerateTests.MachinePath()), "client", "generate", "acme-orders", "--lang", "csharp");

        Assert.True(generated.ExitCode == 0, generated.Described);
        Assert.Equal(["GET /api/portal/apis/acme-orders/client-contract"], portal.Requests.Select(request => request.Line));
        Assert.Equal(("ClientAlreadyAtVersion", "the client of acme-orders is already generated at the version 3.0.0: nothing to migrate."),
            await RefusedAsync(1, portal.Address, "acme-orders", "--to", "3.0.0"));
    }

    [Fact]
    public async Task Without_the_NET_SDK_nothing_can_be_told()
    {
        WriteLock();
        var target = OrdersPortal.Contract("3.0.0");
        using var portal = OrdersPortal.Serving(target, await OrdersPortal.ChangesTo(target));
        var tools = Directory.CreateDirectory(Path.Combine(repository.FullName, "tools"));
        File.CreateSymbolicLink(Path.Combine(tools.FullName, "kiota"), ClientGenerateTests.Kiota());

        var run = await CliRun.In(repository.FullName, ClientGenerateTests.Variables(portal.Address, tools.FullName), "migrate", "acme-orders", "--to", "3.0.0");

        Assert.Equal((1, string.Empty, "the .NET SDK is not in the PATH: nothing can compile your code. Install it: https://dotnet.microsoft.com/download\n"), (run.ExitCode, run.Output, run.Errors));
    }

    [Fact]
    public async Task A_command_it_does_not_accept_ends_with_64()
    {
        Assert.Equal("usage.foundry-url-insecure", (await RefusedAsync(64, "http://foundry.example.com", "acme-orders", "--to", "3.0.0")).Reason);
        Assert.Equal("usage.migrate", (await RefusedAsync(64, "http://127.0.0.1:9", "acme-orders", "--to", "")).Reason);
        Assert.Equal("usage.migrate", (await RefusedAsync(64, "http://127.0.0.1:9", "", "--to", "3.0.0")).Reason);

        var run = await CliRun.Of("migrate", "acme-orders");

        Assert.Equal((64, string.Empty), (run.ExitCode, run.Output));
        Assert.StartsWith("Missing required option: '--to=<version>'", run.Errors, StringComparison.Ordinal);
    }

    // The names of the contract, the paths and the compiler's words are untrusted, wherever they are written.
    [Fact]
    public void Nothing_acts_on_the_terminal()
    {
        const string Escape = "\u001b[2J";
        var change = new BreakingChangeReport("op" + Escape, "GET /", "2" + Escape, ["body", "f" + Escape], "enum-value", "removed") { Value = "v\u202e" };
        var report = new MigrationReport("listed", "api", "1" + Escape, "2")
        {
            TouchedCalls = 1,
            Calls = [new TouchedCallReport("a" + Escape + ".cs", 1, [change]) { Fix = new FixReport(["\tone\t" + Escape], ["\ttwo\u202e", "three\r"]) }],
            Fixes = 1,
            Applied = true,
            ToCheck = [change with { Kind = "new-kind" + Escape }],
            Unexplained = [new UnexplainedLineReport("b.cs", 2, "it's" + Escape)],
            AlreadyFailing = 2,
            Unread = [new UnreadPlaceReport("c" + Escape + ".csproj", null), new UnreadPlaceReport("d.csproj", "net8.0" + Escape)],
        };

        var lines = new MigrationLines(MessageBundle.ForCommandLine(Language.English)).Of(report).ToList();
        var refused = new MigrationLines(MessageBundle.ForCommandLine(Language.English)).Of(report with { Refusal = new CallRefusalReport("x", "one\r\ntwo" + Escape) });

        const string Shown = "\\u001B[2J";
        Assert.Equal(
        [
            "api 1" + Shown + " → 2 · 1 call touched",
            "a" + Shown + ".cs:1 f" + Shown + " v\\u202E removed · op" + Shown + ", response 2" + Shown,
            "  -\tone\t" + Shown,
            "  +\ttwo\\u202E",
            "  +three\\u000D",
            "To check by hand (these breaking changes make no line fail to compile, they are not counted):",
            "  f" + Shown + " new-kind" + Shown + " removed v\\u202E · op" + Shown + ", response 2" + Shown,
            "No longer compile without a breaking change to explain it (not counted):",
            "  b.cs:2 it's" + Shown,
            "2 lines did not compile before the migration: they are not counted.",
            "Not read to the end by the compiler, calls may be missing from this list:",
            "  c" + Shown + ".csproj",
            "  d.csproj (net8.0" + Shown + ")",
            "1 fix applied: a" + Shown + ".cs",
            "Next: the client in src/Generated/Api/ is still the one of version 1" + Shown + ". Generate it again with foundry client generate api --lang csharp --update, which takes the version in force. The calls without a fix are left for you to change.",
        ], lines);
        Assert.Equal(["one", "two" + Shown], refused);
    }

    // One sentence tells how many, in the right number.
    [Theory]
    [InlineData(0, false, "aucun correctif proposé", "no fix proposed")]
    [InlineData(1, false, "1 correctif proposé, rien n'est appliqué sans --apply", "1 fix proposed, nothing is applied without --apply")]
    [InlineData(2, false, "2 correctifs proposés, rien n'est appliqué sans --apply", "2 fixes proposed, nothing is applied without --apply")]
    public void The_last_line_counts_the_fixes(int fixes, bool applied, string french, string english)
    {
        var report = Fixed(fixes, applied);

        Assert.Equal((french, english), (new MigrationLines(MessageBundle.ForCommandLine(Language.French)).Of(report).Last(), new MigrationLines(MessageBundle.ForCommandLine(Language.English)).Of(report).Last()));
    }

    [Theory]
    [InlineData(1, "1 correctif appliqué : a.cs", "1 fix applied: a.cs")]
    [InlineData(2, "2 correctifs appliqués : a.cs", "2 fixes applied: a.cs")]
    public void What_was_written_is_told_with_its_files_then_what_to_do_next(int fixes, string french, string english)
    {
        var report = Fixed(fixes, applied: true);

        Assert.Equal((french, english), (new MigrationLines(MessageBundle.ForCommandLine(Language.French)).Of(report).SkipLast(1).Last(), new MigrationLines(MessageBundle.ForCommandLine(Language.English)).Of(report).SkipLast(1).Last()));
    }

    [Fact]
    public void With_apply_and_nothing_to_write_nothing_is_told_as_written()
    {
        var call = new TouchedCall(new SourceLine(new RepositoryPath("a.cs"), 1), []);
        var touched = new TouchedCallsViewModel(new ClientMigration(ApiIdentity.Of("api", "1"), new ApiVersion("2")), [call], []) { Fixes = [new CallFixViewModel(call, MissingFix.NoPublishedGuide, null)] };

        var report = MigrationReport.Of(touched, applied: true);

        Assert.Equal((0, false), (report.Fixes, report.Applied));
        Assert.Equal("no fix proposed", new MigrationLines(MessageBundle.ForCommandLine(Language.English)).Of(report).Last());
    }

    [Fact]
    public void Nothing_is_said_of_fixes_when_no_call_is_touched() =>
        Assert.Equal(["api 1 → 2 · no call touched"], new MigrationLines(MessageBundle.ForCommandLine(Language.English)).Of(Fixed(0, applied: true) with { TouchedCalls = 0, Calls = [] }));

    // Why a call has no fix is told in both languages, whatever the reason; and so is a repository left half fixed.
    [Fact]
    public void Each_reason_has_its_words() => Assert.All(
        Enum.GetNames<MissingFix>().Where(name => name != nameof(MissingFix.None)).Select(name => "migrate.noFix." + name).Append(FixesNotWrittenException.Reason).Append(FixesNotWrittenException.Reason + ".left"),
        key => Assert.True(MessageBundle.ForCommandLine(Language.French).Has(key) && MessageBundle.ForCommandLine(Language.English).Has(key), key));

    [Fact]
    public void A_repository_left_half_fixed_is_told_file_by_file()
    {
        var refused = new MigrationRefusals(MessageBundle.ForCommandLine(Language.French)).Of(new FixesNotWrittenException([new RepositoryPath("b.cs")], [new RepositoryPath("a.cs")]));

        Assert.Equal(("FixesNotWritten.left", "les correctifs n'ont pas pu être tous écrits, à cause de b.cs, et ces fichiers, déjà corrigés, n'ont pas pu être remis comme avant : a.cs. Comparez-les à votre dernier commit."), (refused.Reason, refused.Message));
    }

    private static MigrationReport Fixed(int fixes, bool applied) => new("listed", "api", "1", "2")
    {
        TouchedCalls = 2,
        Calls = [.. Enumerable.Range(1, 2).Select(line => new TouchedCallReport("a.cs", line, [new BreakingChangeReport("op", "GET /", "200", ["body", "f"], "property", "removed")]) { Fix = line <= fixes ? new FixReport(["a"], ["b"]) : null, NoFix = line <= fixes ? null : "NoPublishedGuide" })],
        ToCheck = [],
        Unexplained = [],
        AlreadyFailing = 0,
        Unread = [],
        Fixes = fixes,
        Applied = applied,
    };

    // Each breaking change the portal classifies has its words, in both languages: none is told by its code.
    [Theory]
    [InlineData("removed", "operation", "response", "parameter", "body", "property", "required", "type", "typed", "nullable", "enumeration", "enum-value", "alternative")]
    [InlineData("added", "property", "parameter", "required", "typed", "enumeration", "unresolved")]
    public void Each_kind_of_breaking_change_has_its_words(string sign, params string[] kinds) => Assert.All(
        kinds.Select(kind => "migrate.change." + kind + "." + sign),
        key => Assert.True(MessageBundle.ForCommandLine(Language.French).Has(key) && MessageBundle.ForCommandLine(Language.English).Has(key), key));

    /// <summary>The refusal of this command, told alike on the error output and in the document.</summary>
    private Task<(string Reason, string Message)> RefusedAsync(int code, string address, params string[] typed) =>
        RefusalAsync(code, ClientGenerateTests.Variables(address, ClientGenerateTests.MachinePath()), typed);

    /// <summary>The refusal of a machine whose PATH holds neither Kiota nor dotnet, in the language of this locale.</summary>
    private Task<(string Reason, string Message)> RefusedWithoutToolAsync(string address, string locale, string api)
    {
        var variables = ClientGenerateTests.Variables(address, "/nowhere");
        variables["LANG"] = locale;
        return RefusalAsync(1, variables, [api, "--to", "3.0.0"]);
    }

    private async Task<(string Reason, string Message)> RefusalAsync(int code, Dictionary<string, string> variables, string[] typed)
    {
        variables["FOUNDRY_TOKEN"] = "jeton-de-karim";
        var line = await CliRun.In(repository.FullName, variables, ["migrate", .. typed]);
        var run = await CliRun.In(repository.FullName, variables, ["migrate", .. typed, "--json"]);
        Assert.Equal((code, string.Empty, code, string.Empty), (line.ExitCode, line.Output, run.ExitCode, run.Errors));
        var document = await PublishedDocument.ReadAsync("migration-calls", run.Output);
        Assert.Equal((code == 64 ? "usage-error" : "unavailable", typed[0], typed[2]), (Text(document, "outcome"), Text(document, "api"), Text(document, "to")));
        Assert.All(document.EnumerateObject().Where(member => member.Name is not ("schemaVersion" or "outcome" or "api" or "to" or "refusal")), member => Assert.Equal(JsonValueKind.Null, member.Value.ValueKind));
        var refusal = document.GetProperty("refusal");
        Assert.Equal(line.Errors, Text(refusal, "message") + "\n");
        return (Text(refusal, "reason"), Text(refusal, "message"));
    }

    private static string Text(JsonElement element, string name) => element.GetProperty(name).GetString()!;

    /// <summary>The repository holds this one of the reference.</summary>
    private void Holds(string name)
    {
        var reference = Path.Combine(CheckoutRepository.Reference, name);
        foreach (var file in Directory.EnumerateFiles(reference, "*", SearchOption.AllDirectories))
        {
            var copy = Path.Combine(repository.FullName, Path.GetRelativePath(reference, file));
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.Copy(file, copy);
        }
    }

    private void WriteLock(string? kiota = null, string language = "CSharp", string client = "src/Generated/AcmeOrders", string contract = "AcmeOrders")
    {
        var file = Path.Combine(repository.FullName, client, "kiota-lock.json");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, $$"""
            {
              "descriptionLocation": "../{{contract}}-2.4.1.openapi.yaml",
              "kiotaVersion": "{{kiota ?? new PinnedKiota().Generator().Version.Value}}",
              "language": "{{language}}",
              "includePatterns": ["/orders/{orderId}#GET", "/orders#POST"],
              "excludePatterns": []
            }
            """);
    }
}
