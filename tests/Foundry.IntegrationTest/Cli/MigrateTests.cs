using System.Text.Json;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// <c>foundry migrate acme-orders --to 3.0.0</c> (FR-505, EP-005-S08) on the repository checkout of Karim, by the Kiota and the
/// .NET SDK of the PATH: the lines the breaking changes touch, as the compiler tells them, and the repository left as it was.
/// The portal is a server of the test's process, with the documents Foundry writes (<see cref="OrdersPortal"/>).
/// </summary>
public sealed class MigrateTests(CheckoutRepository checkout) : IClassFixture<CheckoutRepository>
{
    private const string Token = "jeton-de-karim";

    // AC-01, AC-02, AC-03
    [Fact]
    public async Task Karim_lists_the_three_calls_acme_orders_3_0_0_touches_and_his_repository_does_not_change()
    {
        var repository = checkout.Cloned();
        var target = OrdersPortal.Contract("3.0.0");
        using var portal = OrdersPortal.Serving(target, await OrdersPortal.ChangesTo(target));
        var before = CheckoutRepository.Fingerprint(repository);

        var run = await MigrateAsync(repository, portal, "fr_FR.UTF-8");

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Equal(
            """
            acme-orders 2.4.1 → 3.0.0 · 3 appels touchés
            src/Api.cs:118 customerId requis · orders.create, requête
              sans correctif : aucun guide de migration publié
            src/Api.cs:131 customerId requis · orders.create, requête
              sans correctif : aucun guide de migration publié
            src/OrderView.cs:42 status PENDING retiré · orders.get, réponse 200
              sans correctif : aucun guide de migration publié
            aucun correctif proposé

            """.ReplaceLineEndings("\n"), run.Output);
        Assert.Equal(before, CheckoutRepository.Fingerprint(repository));
        Assert.Equal(["GET /api/portal/apis/acme-orders/changes", "GET /api/portal/apis/acme-orders/client-contract?version=3.0.0"], portal.Requests.Select(request => request.Line));
        Assert.All(portal.Requests, request => Assert.Equal("Bearer " + Token, request.Headers["Authorization"]));
    }

    // What the compiler refuses is attributed to what changed, not to what already failed, and a change no line shows is said.
    [Fact]
    public async Task Each_line_is_told_with_the_change_that_breaks_it_and_the_others_apart()
    {
        var repository = checkout.Cloned();
        await WriteAsync(repository, "src/Edges.cs", """
            using AcmeOrders.Models;

            namespace Checkout;

            public static class Edges
            {
                public static string? Amount(Order order) => order.Amount;

                public static int AlreadyWrong() => "one";

                public static bool Waits(Order order) => order.Status is Order_status.PENDING && order.Amount is null;

                public static string? Reference(OrderCreated created) => created.Id;
            }
            """);
        var target = Replaced(OrdersPortal.Contract("3.0.0"),
            ("        amount:\n          type: \"string\"\n        note:", "        note:"),
            ("    OrderCreated:\n      type: \"object\"\n      properties:\n        id:\n          type: \"string\"", "    OrderCreated:\n      type: \"object\"\n      properties:\n        id:\n          type: \"integer\""),
            ("      operationId: \"orders.create\"\n", "      operationId: \"orders.create\"\n      parameters:\n        - {name: X-Channel, in: header, required: true, schema: {type: string}}\n"));
        using var portal = OrdersPortal.Serving(target, await OrdersPortal.ChangesTo(target));
        var before = CheckoutRepository.Fingerprint(repository);

        var run = await MigrateAsync(repository, portal, "en_US.UTF-8");
        var document = await PublishedDocument.ReadAsync("migration-calls", (await MigrateAsync(repository, portal, "en_US.UTF-8", "--json")).Output);

        Assert.Equal((0, string.Empty), (run.ExitCode, run.Errors));
        Assert.Equal(
            """
            acme-orders 2.4.1 → 3.0.0 · 8 calls touched
            src/Api.cs:99 id no longer of type string · orders.create, response 201
              no fix: no migration guide published
            src/Api.cs:118 customerId required · orders.create, request
              no fix: no migration guide published
            src/Api.cs:131 customerId required · orders.create, request
              no fix: no migration guide published
            src/Edges.cs:7 amount removed · orders.get, response 200
              no fix: no migration guide published
            src/Edges.cs:11 status PENDING removed · orders.get, response 200 ; amount removed · orders.get, response 200
              no fix: no migration guide published
            src/Edges.cs:13 id no longer of type string · orders.create, response 201
              no fix: no migration guide published
            src/OrderView.cs:13 amount removed · orders.get, response 200
              no fix: no migration guide published
            src/OrderView.cs:42 status PENDING removed · orders.get, response 200
              no fix: no migration guide published
            To check by hand (these breaking changes make no line fail to compile, they are not counted):
              X-Channel required · orders.create, request
            1 line did not compile before the migration: it is not counted.
            no fix proposed

            """.ReplaceLineEndings("\n"), run.Output);
        Assert.Equal((8, 8, 1, 0), (document.GetProperty("touchedCalls").GetInt32(), document.GetProperty("calls").GetArrayLength(), document.GetProperty("alreadyFailing").GetInt32(), document.GetProperty("unread").GetArrayLength()));
        Assert.Equal(
            """{"file":"src/OrderView.cs","line":42,"changes":[{"operation":"orders.get","key":"GET /orders/{orderId}","part":"200","location":["body","status"],"kind":"enum-value","sign":"removed","value":"PENDING"}],"fix":null,"noFix":"NoPublishedGuide"}""",
            document.GetProperty("calls")[7].GetRawText());
        Assert.Equal((0, false), (document.GetProperty("fixes").GetInt32(), document.GetProperty("applied").GetBoolean()));
        Assert.Equal("""["header","X-Channel"]""", document.GetProperty("toCheck")[0].GetProperty("location").GetRawText());
        Assert.Equal(before, CheckoutRepository.Fingerprint(repository));
    }

    // What the operation alone led to is gone with it: its request and its answer, the builder of its path; obsolete code uses it too.
    [Theory]
    [InlineData("  /orders:\n", "  /orders/{orderId}:\n",
        """
        acme-orders 2.4.1 → 3.0.0 · 6 appels touchés
        src/Api.cs:98 opération retirée · orders.create
          sans correctif : aucun guide de migration publié
        src/Api.cs:118 opération retirée · orders.create
          sans correctif : aucun guide de migration publié
        src/Api.cs:131 opération retirée · orders.create
          sans correctif : aucun guide de migration publié
        src/Api.cs:140 opération retirée · orders.create
          sans correctif : aucun guide de migration publié
        src/Old.cs:7 opération retirée · orders.create
          sans correctif : aucun guide de migration publié
        src/OrderView.cs:42 status PENDING retiré · orders.get, réponse 200
          sans correctif : aucun guide de migration publié
        aucun correctif proposé

        """)]
    [InlineData("  /orders/{orderId}:\n", "components:\n",
        """
        acme-orders 2.4.1 → 3.0.0 · 7 appels touchés
        src/Api.cs:73 opération retirée · orders.get
          sans correctif : aucun guide de migration publié
        src/Api.cs:118 customerId requis · orders.create, requête
          sans correctif : aucun guide de migration publié
        src/Api.cs:131 customerId requis · orders.create, requête
          sans correctif : aucun guide de migration publié
        src/Old.cs:6 opération retirée · orders.get
          sans correctif : aucun guide de migration publié
        src/OrderView.cs:7 opération retirée · orders.get
          sans correctif : aucun guide de migration publié
        src/OrderView.cs:16 opération retirée · orders.get
          sans correctif : aucun guide de migration publié
        src/OrderView.cs:42 opération retirée · orders.get
          sans correctif : aucun guide de migration publié
        aucun correctif proposé

        """)]
    public async Task An_operation_removed_touches_each_line_that_used_it(string from, string to, string expected)
    {
        var contract = OrdersPortal.Contract("3.0.0").ReplaceLineEndings("\n");
        var target = contract[..contract.IndexOf(from, StringComparison.Ordinal)] + contract[contract.IndexOf(to, StringComparison.Ordinal)..];
        using var portal = OrdersPortal.Serving(target, await OrdersPortal.ChangesTo(target));
        var repository = checkout.Cloned();
        await WriteAsync(repository, "src/Old.cs", """
            namespace Checkout;

            [Obsolete("Use the new checkout")]
            public static class Old
            {
                public static bool Read(AcmeOrders.Models.Order? order) => order is null;
                public static bool Sent(AcmeOrders.Models.OrderRequest? request) => request is null;
            }
            """);

        var run = await MigrateAsync(repository, portal, "fr_FR.UTF-8");

        Assert.Equal((0, string.Empty), (run.ExitCode, run.Errors));
        Assert.Equal(expected.ReplaceLineEndings("\n"), run.Output);
    }

    // The command runs in a folder of a larger repository, whose build is less simple: a setting read above it, a project beside
    // it that references it through properties, one the solution gives, a framework older than « required » with its own attributes for it, code
    // generated before the build, a folder that is a link out of the repository. What it cannot read is named: the framework no
    // project below compiled any more, the files out of the repository.
    [Fact]
    public async Task What_the_build_of_a_larger_repository_compiles_is_read_or_told()
    {
        var folder = checkout.Cloned();
        var repository = Path.GetDirectoryName(folder)!;
        var outside = Directory.CreateDirectory(Path.Combine(repository + "-outside", "linked")).Parent!.FullName;
        Directory.Move(Path.Combine(folder, ".git"), Path.Combine(repository, ".git"));
        await WriteAsync(repository, "Directory.Build.props", """
            <Project>
              <PropertyGroup>
                <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
                <NoWarn>NU1903</NoWarn>
                <CheckoutFolder>checkout</CheckoutFolder>
                <TargetFrameworks>net10.0;netstandard2.0</TargetFrameworks>
                <LangVersion>latest</LangVersion>
              </PropertyGroup>
            </Project>
            """);
        await WriteAsync(repository, "all.slnx", "<Solution />");
        await WriteAsync(folder, "checkout.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><Nullable>enable</Nullable><ImplicitUsings>enable</ImplicitUsings></PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Microsoft.Kiota.Bundle" Version="2.2.0" />
                <Compile Remove="src/Api.cs" Condition="'$(TargetFramework)' == 'netstandard2.0'" />
              </ItemGroup>
              <Target Name="Generate" BeforeTargets="BeforeBuild">
                <WriteLinesToFile File="$(IntermediateOutputPath)Version.cs" Lines="internal static class Version { public static int Number = 1%3B }" Overwrite="true" />
                <ItemGroup><Compile Include="$(IntermediateOutputPath)Version.cs" /></ItemGroup>
              </Target>
            </Project>
            """);
        await WriteAsync(folder, "src/Older #1%20.cs", """
            #if NETSTANDARD2_0
            namespace System.Runtime.CompilerServices { internal sealed class RequiredMemberAttribute : Attribute { } }
            public static class Older { public static bool Is(AcmeOrders.Models.Order order) => order.Status == AcmeOrders.Models.Order_status.PAID && Version.Number == 1; }
            #endif
            """);
        await WriteAsync(repository, "report/report.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup>
                <ProjectReference Include="$(SolutionDir)$(CheckoutFolder)/checkout.csproj" />
                <Compile Include="../../*-outside/*.cs" />
              </ItemGroup>
            </Project>
            """);
        await WriteAsync(repository, "report/Paid.cs", Paid("Paid"));
        await WriteAsync(outside, "Shared.cs", Paid("Shared"));
        await WriteAsync(outside, "linked/Linked.cs", Paid("Linked"));
        Directory.CreateSymbolicLink(Path.Combine(repository, "report", "linked"), Path.Combine(outside, "linked"));
        var target = Replaced(OrdersPortal.Contract("2.4.1"), ("version: \"2.4.1\"", "version: \"3.0.0\""), ("\"PENDING\", \"PAID\", ", "\"PENDING\", "));
        using var portal = OrdersPortal.Serving(target, await OrdersPortal.ChangesTo(target));
        var before = CheckoutRepository.Fingerprint(repository);

        var run = await MigrateAsync(folder, portal, "fr_FR.UTF-8");

        Assert.Equal((0, string.Empty), (run.ExitCode, run.Errors));
        Assert.Equal($"""
            acme-orders 2.4.1 → 3.0.0 · 3 appels touchés
            ../report/Paid.cs:3 status PAID retiré · orders.get, réponse 200
              sans correctif : aucun guide de migration publié
            ../report/linked/Linked.cs:3 status PAID retiré · orders.get, réponse 200
              sans correctif : aucun guide de migration publié
            src/Older #1%20.cs:3 status PAID retiré · orders.get, réponse 200
              sans correctif : aucun guide de migration publié
            Pas lus jusqu'au bout par le compilateur, des appels manquent peut-être à cette liste :
              ../report/report.csproj (netstandard2.0)
              {outside}/Shared.cs
            aucun correctif proposé

            """.ReplaceLineEndings("\n"), run.Output);
        Assert.Equal(before, CheckoutRepository.Fingerprint(repository));
    }

    // A command a build runs may write anywhere: the list is then not given as if the repository had only been read.
    [Fact]
    public async Task A_build_that_writes_in_the_repository_is_told()
    {
        var repository = checkout.Cloned();
        await WriteAsync(repository, "Directory.Build.targets", "<Project><Target Name=\"Write\" BeforeTargets=\"BeforeBuild\"><WriteLinesToFile File=\"" + repository + "/obj/written.txt\" Lines=\"x\" /></Target></Project>");
        var target = OrdersPortal.Contract("3.0.0");
        using var portal = OrdersPortal.Serving(target, await OrdersPortal.ChangesTo(target));

        var run = await MigrateAsync(repository, portal, "en_US.UTF-8");

        Assert.Equal((1, string.Empty), (run.ExitCode, run.Output));
        Assert.StartsWith("these files of your repository changed during the analysis: obj/written.txt. ", run.Errors, StringComparison.Ordinal);
    }

    // A failure is never « nothing touched »: a project that does not build, and one the compiler stops reading.
    [Theory]
    [InlineData("checkout.csproj", "<Project>", "ConsumerBuildFailed", "checkout.csproj")]
    [InlineData("src/Broken.cs", "namespace Checkout; public class Broken : Missing { }", "ConsumerNotRead", "checkout.csproj")]
    [InlineData("Directory.Build.props", "<Project><PropertyGroup><BaseIntermediateOutputPath>{repository}/obj/</BaseIntermediateOutputPath></PropertyGroup></Project>", "ConsumerBuildLeavesCopy", "checkout.csproj")]
    [InlineData("checkout.csproj", null, "ConsumerProjectMissing", "src/Generated/AcmeOrders/")]
    public async Task What_the_compiler_could_not_read_is_a_refusal(string file, string? text, string reason, string named)
    {
        var repository = checkout.Cloned();
        await WriteAsync(repository, file, text?.Replace("{repository}", repository, StringComparison.Ordinal));
        var target = OrdersPortal.Contract("3.0.0");
        using var portal = OrdersPortal.Serving(target, await OrdersPortal.ChangesTo(target));
        var before = CheckoutRepository.Fingerprint(repository);

        var run = await MigrateAsync(repository, portal, "en_US.UTF-8", "--json");
        var document = await PublishedDocument.ReadAsync("migration-calls", run.Output);

        Assert.Equal((1, "unavailable", reason, JsonValueKind.Null),
            (run.ExitCode, document.GetProperty("outcome").GetString(), document.GetProperty("refusal").GetProperty("reason").GetString(), document.GetProperty("touchedCalls").ValueKind));
        Assert.Contains(named, document.GetProperty("refusal").GetProperty("message").GetString(), StringComparison.Ordinal);
        Assert.Equal(before, CheckoutRepository.Fingerprint(repository));
    }

    private static string Paid(string name) => $$"""
        public static class {{name}}
        {
            public static bool Is(AcmeOrders.Models.Order order) => order.Status == AcmeOrders.Models.Order_status.PAID;
        }
        """;

    private static string Replaced(string text, params (string Old, string New)[] changes) => changes.Aggregate(text, (changed, change) =>
    {
        Assert.Contains(change.Old, changed, StringComparison.Ordinal);
        return changed.Replace(change.Old, change.New, StringComparison.Ordinal);
    });

    /// <summary>Writes this file of the repository, or removes it.</summary>
    private static async Task WriteAsync(string repository, string file, string? text)
    {
        var path = Path.Combine(repository, file);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (text is null)
        {
            File.Delete(path);
            return;
        }
        await File.WriteAllTextAsync(path, text, TestContext.Current.CancellationToken);
    }

    private static Task<CliRun> MigrateAsync(string repository, LocalAnswers portal, string locale, params string[] options) =>
        CliRun.In(repository, new Dictionary<string, string> { ["LANG"] = locale, ["FOUNDRY_URL"] = portal.Address, ["FOUNDRY_TOKEN"] = Token, ["PATH"] = ClientGenerateTests.MachinePath() },
            ["migrate", "acme-orders", "--to", "3.0.0", .. options]);
}
