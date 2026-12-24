using System.Diagnostics;
using System.Text;
using Foundry.Application.Catalogue;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// The fixes of <c>foundry migrate acme-orders --to 3.0.0</c> (FR-505) on the repository checkout of Karim, by the Kiota and the
/// .NET SDK of the PATH: the change a published guide describes, made to his own lines, shown and written only with
/// <c>--apply</c>. The guides hold the calls Foundry writes; in version 3.0.0, <c>coupon</c> leaves the request too.
/// </summary>
public sealed class MigrateFixesTests(CheckoutRepository checkout) : IClassFixture<CheckoutRepository>
{
    private const string Listed = """
        acme-orders 2.4.1 → 3.0.0 · 4 appels touchés
        src/Api.cs:118 customerId requis · orders.create, requête
          -        var created = await orders.Orders.PostAsync(new OrderRequest { Amount = amount }, cancellationToken: cancellation);
          +        var created = await orders.Orders.PostAsync(new OrderRequest { Amount = amount, CustomerId = customerId }, cancellationToken: cancellation);
        src/Api.cs:131 customerId requis · orders.create, requête
          -        var created = await orders.Orders.PostAsync(new OrderRequest { Amount = amount }, cancellationToken: cancellation);
          +        var created = await orders.Orders.PostAsync(new OrderRequest { Amount = amount, CustomerId = customerId }, cancellationToken: cancellation);
        src/Api.cs:140 coupon retiré · orders.create, requête
          -        var created = await orders.Orders.PostAsync(new OrderRequest { CustomerId = customer, Coupon = coupon, Amount = amount }, cancellationToken: cancellation);
          +        var created = await orders.Orders.PostAsync(new OrderRequest { CustomerId = customer, Amount = amount }, cancellationToken: cancellation);
        src/OrderView.cs:42 status PENDING retiré · orders.get, réponse 200
          sans correctif : transformation du guide inapplicable

        """;

    private const string Without = "await client.Orders.PostAsync(new()\n{\n    Amount = \"42.00\",\n});";
    private const string Read = "await client.Orders[\"ord-1042\"].GetAsync();";

    private static readonly Dictionary<string, ChangeGuideViewModel> Guides = new()
    {
        ["body/customerId"] = OrdersPortal.Guide(Without, "await client.Orders.PostAsync(new()\n{\n    CustomerId = \"cus-77\",\n    Amount = \"42.00\",\n});"),
        ["body/coupon"] = OrdersPortal.Guide("await client.Orders.PostAsync(new()\n{\n    Amount = \"42.00\",\n    Coupon = \"NOEL\",\n});", Without),
        ["body/status"] = OrdersPortal.Guide(Read, Read),
    };

    // AC-01
    [Fact]
    public async Task Karim_sees_the_fix_of_each_call_and_nothing_is_written()
    {
        var repository = checkout.Cloned();
        using var portal = await PortalAsync(Guides);
        var before = CheckoutRepository.Fingerprint(repository);

        var run = await MigrateAsync(repository, portal);

        Assert.Equal((0, string.Empty), (run.ExitCode, run.Errors));
        Assert.Equal((Listed + "3 correctifs proposés, rien n'est appliqué sans --apply\n").ReplaceLineEndings("\n"), run.Output);
        Assert.Equal(before, CheckoutRepository.Fingerprint(repository));
    }

    // AC-02: what git tells of the repository is what was shown, line for line.
    [Fact]
    public async Task With_apply_the_changes_of_the_repository_are_the_diffs_shown()
    {
        var repository = checkout.Cloned();
        Directory.Delete(Path.Combine(repository, ".git"));
        await GitAsync(repository, "init", "-q");
        await GitAsync(repository, "add", ".");
        await GitAsync(repository, "-c", "user.name=Karim", "-c", "user.email=karim@checkout.example", "commit", "-q", "-m", "checkout");
        using var portal = await PortalAsync(Guides);

        var run = await MigrateAsync(repository, portal, "--apply");

        Assert.Equal((0, string.Empty), (run.ExitCode, run.Errors));
        Assert.Equal((Listed + """
            3 correctifs appliqués : src/Api.cs
            Ensuite : le client de src/Generated/AcmeOrders/ est toujours celui de la version 2.4.1. Générez-le de nouveau avec foundry client generate acme-orders --lang csharp --update, qui prend la version en vigueur. Les appels sans correctif restent à adapter à la main.

            """).ReplaceLineEndings("\n"), run.Output);
        Assert.Equal(" M src/Api.cs\n", await GitAsync(repository, "status", "--porcelain"));
        Assert.Equal(Changes(run.Output, "  "), Changes(await GitAsync(repository, "diff", "-U0"), string.Empty));
        Assert.Equal(6, Changes(run.Output, "  ").Count);
        // Nothing is left to fix, but for the call without fix.
        Assert.StartsWith("acme-orders 2.4.1 → 3.0.0 · 1 appel touché\n", (await MigrateAsync(repository, portal, "--apply")).Output, StringComparison.Ordinal);
        Assert.Equal(" M src/Api.cs\n", await GitAsync(repository, "status", "--porcelain"));
    }

    // AC-03
    [Fact]
    public async Task A_call_whose_change_has_no_published_guide_is_told_without_fix_and_left_as_it_is()
    {
        var repository = checkout.Cloned();
        // An object on several lines: customerId would be written on the one of coupon, which has no fix, then under it.
        const string Split = """
            using AcmeOrders.Models;

            namespace Checkout;

            public static class Split
            {
                public static OrderRequest Beside(string amount, string customerId, string coupon) => new OrderRequest
                    { Amount = amount, Coupon = coupon };

                public static OrderRequest Under(string amount, string customerId, string coupon) => new OrderRequest
                {
                    Amount = amount,
                    Coupon = coupon,
                };
            }

            """;
        await File.WriteAllTextAsync(Path.Combine(repository, "src/Split.cs"), Split, TestContext.Current.CancellationToken);
        using var portal = await PortalAsync(new Dictionary<string, ChangeGuideViewModel> { ["body/customerId"] = Guides["body/customerId"] });
        var before = await File.ReadAllLinesAsync(Path.Combine(repository, "src/Api.cs"), TestContext.Current.CancellationToken);

        var run = await MigrateAsync(repository, portal, "--apply");

        Assert.Equal((0, string.Empty), (run.ExitCode, run.Errors));
        Assert.Contains("src/Api.cs:140 coupon retiré · orders.create, requête\n  sans correctif : aucun guide de migration publié\n", run.Output, StringComparison.Ordinal);
        Assert.Contains("src/Split.cs:7 customerId requis · orders.create, requête\n  sans correctif : transformation du guide inapplicable\nsrc/Split.cs:8 coupon retiré · orders.create, requête\n  sans correctif : aucun guide de migration publié\n", run.Output, StringComparison.Ordinal);
        Assert.Contains("src/Split.cs:10 customerId requis · orders.create, requête\n  +        CustomerId = customerId,\nsrc/Split.cs:13 coupon retiré · orders.create, requête\n  sans correctif : aucun guide de migration publié\n", run.Output, StringComparison.Ordinal);
        Assert.Contains("\n3 correctifs appliqués : src/Api.cs, src/Split.cs\n", run.Output, StringComparison.Ordinal);
        Assert.Equal(Split.Replace("        Coupon = coupon,\n", "        Coupon = coupon,\n        CustomerId = customerId,\n", StringComparison.Ordinal), await File.ReadAllTextAsync(Path.Combine(repository, "src/Split.cs"), TestContext.Current.CancellationToken));
        var after = await File.ReadAllLinesAsync(Path.Combine(repository, "src/Api.cs"), TestContext.Current.CancellationToken);
        Assert.Equal([118, 131], Enumerable.Range(1, before.Length).Where(line => before[line - 1] != after[line - 1]));
    }

    // The person's own code: written otherwise, in a file of another encoding, or where the value of the field is not there. Each fix
    // is made as they write, compiles against 3.0.0, or is absent; a generated file is never one.
    [Fact]
    public async Task A_fix_is_made_as_the_person_writes_or_not_at_all()
    {
        var repository = checkout.Cloned();
        byte[] windows = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("""
            using AcmeOrders.Models;

            namespace Checkout;

            public sealed class Shapes
            {
                private readonly string _customerId = "é".Trim();

                public OrderRequest Lines(string amount) => new()
                {
                    Amount = amount, // en euros
                };

                public static OrderRequest Static(string amount) => new() { Amount = amount };

                public static OrderRequest Other(string amount, string customer) => new OrderRequest { Amount = amount };

                public static OrderRequest Later(string customerId)
                {
                    var request = new OrderRequest();
                    request.CustomerId = customerId;
                    return request;
                }

                public static OrderRequest Trimmed(string amount)
                {
                    var customerId = amount.Trim();
                    return new OrderRequest { Amount = amount };
                }
            }

            internal static class Claims
            {
                private const string CustomerId = "customer_id";

                public static OrderRequest Named(string amount) => new OrderRequest { Amount = amount };
            }
            """.ReplaceLineEndings("\r\n"))];
        await File.WriteAllBytesAsync(Path.Combine(repository, "src/Shapes.cs"), windows, TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(repository, "src/Made.g.cs"), "namespace Checkout; public static class Made { public static AcmeOrders.Models.OrderRequest Of(string customerId) => new AcmeOrders.Models.OrderRequest(); }\n", TestContext.Current.CancellationToken);
        using var portal = await PortalAsync(Guides);

        var run = await MigrateAsync(repository, portal, "--apply", "--json");

        Assert.Equal((0, string.Empty), (run.ExitCode, run.Errors));
        var document = await PublishedDocument.ReadAsync("migration-calls", run.Output);
        Assert.Equal((5, true), (document.GetProperty("fixes").GetInt32(), document.GetProperty("applied").GetBoolean()));
        Assert.Equal(
        [
            "src/Api.cs:118 ", "src/Api.cs:131 ", "src/Api.cs:140 ", "src/Made.g.cs:1 FileNotChangeable", "src/OrderView.cs:42 GuideNotApplicable",
            "src/Shapes.cs:9 ", "src/Shapes.cs:14 NoValueOfItsName", "src/Shapes.cs:16 NoValueOfItsName", "src/Shapes.cs:20 GuideNotApplicable",
            "src/Shapes.cs:28 ", "src/Shapes.cs:36 GuideNotApplicable",
        ], document.GetProperty("calls").EnumerateArray().Select(call => call.GetProperty("file").GetString() + ":" + call.GetProperty("line").GetInt32() + " " + call.GetProperty("noFix").GetString()));
        Assert.Equal("""{"before":[],"after":["        CustomerId = _customerId,"]}""", document.GetProperty("calls")[5].GetProperty("fix").GetRawText());
        Assert.Equal(Encoding.UTF8.GetString(windows).Replace("// en euros\r\n", "// en euros\r\n        CustomerId = _customerId,\r\n", StringComparison.Ordinal)
            .Replace("return new OrderRequest { Amount = amount }", "return new OrderRequest { Amount = amount, CustomerId = customerId }", StringComparison.Ordinal), Encoding.UTF8.GetString(await File.ReadAllBytesAsync(Path.Combine(repository, "src/Shapes.cs"), TestContext.Current.CancellationToken)));
    }

    // The client in a project of its own, which the one that calls it references: MSBuild then meets it twice in the same run. With
    // the settings of a strict build, whose analyzers judge the code of Karim, not the file Foundry adds to each project.
    [Theory]
    [InlineData("")]
    [InlineData("<TreatWarningsAsErrors>true</TreatWarningsAsErrors><AnalysisMode>Recommended</AnalysisMode>")]
    [InlineData("<TreatWarningsAsErrors>true</TreatWarningsAsErrors><AnalysisMode>All</AnalysisMode><EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild><NoWarn>$(NoWarn);CA2007;CA1062;CA1515;CA1056;CA1054;CA1032;CA1303</NoWarn>")]
    public async Task The_fixes_are_found_when_the_client_is_a_project_of_its_own(string settings)
    {
        var repository = checkout.Cloned();
        var app = Path.Combine(repository, "checkout.csproj");
        var alone = await File.ReadAllTextAsync(app, TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(repository, "src/Generated/Shop.Client.csproj"), alone, TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(app, alone.Replace("</Project>", "<ItemGroup><Compile Remove=\"src/Generated/**\" /><ProjectReference Include=\"src/Generated/Shop.Client.csproj\" /></ItemGroup></Project>", StringComparison.Ordinal), TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(repository, "Directory.Build.props"), "<Project><PropertyGroup>" + settings + "</PropertyGroup></Project>\n", TestContext.Current.CancellationToken);
        using var portal = await PortalAsync(Guides);

        var run = await MigrateAsync(repository, portal);

        Assert.Equal((0, string.Empty), (run.ExitCode, run.Errors));
        Assert.Equal((Listed + "3 correctifs proposés, rien n'est appliqué sans --apply\n").ReplaceLineEndings("\n"), run.Output);
    }

    // coupon becomes voucher, required or not: the portal sees a field gone and another added. The value of the first is never
    // taken away while the second is not given, on one line as on several.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_value_of_a_field_renamed_is_never_taken_away(bool required)
    {
        var repository = checkout.Cloned();
        const string code = """
            using AcmeOrders.Models;

            namespace Checkout;

            public static class Rename
            {
                public static OrderRequest Lines(string amount, string customer, string coupon) => new OrderRequest
                {
                    Amount = amount,
                    CustomerId = customer,
                    Coupon = coupon,
                };

                public static OrderRequest Line(string amount, string customer, string coupon) => new OrderRequest { Amount = amount, CustomerId = customer, Coupon = coupon };

                public static OrderRequest Both(string amount, string customer, string coupon, string voucher) => new OrderRequest
                {
                    Amount = amount,
                    CustomerId = customer,
                    Coupon = coupon,
                };
            }

            """;
        await File.WriteAllTextAsync(Path.Combine(repository, "src/Rename.cs"), code, TestContext.Current.CancellationToken);
        var target = Target().Replace("        amount:\n          type: \"string\"\n", "        amount:\n          type: \"string\"\n        voucher:\n          type: \"string\"\n", StringComparison.Ordinal);
        target = required ? target.Replace("[\"amount\", \"customerId\"]", "[\"amount\", \"customerId\", \"voucher\"]", StringComparison.Ordinal) : target;
        var guides = new Dictionary<string, ChangeGuideViewModel>(Guides) { ["body/voucher"] = OrdersPortal.Guide(Without, Without.Replace("});", "    Voucher = \"NOEL\",\n});", StringComparison.Ordinal)) };
        using var portal = OrdersPortal.Serving(target, await OrdersPortal.ChangesTo(target, guides: guides));

        var run = await MigrateAsync(repository, portal, "--apply", "--json");

        Assert.Equal((0, string.Empty), (run.ExitCode, run.Errors));
        var document = await PublishedDocument.ReadAsync("migration-calls", run.Output);
        var renamed = document.GetProperty("calls").EnumerateArray().Where(call => call.GetProperty("file").GetString() == "src/Rename.cs").Select(call => call.GetProperty("line").GetInt32() + " " + call.GetProperty("noFix").GetString());
        Assert.Equal(required
            ? ["7 NoValueOfItsName", "11 GuideNotApplicable", "14 NoValueOfItsName", "16 ", "20 "]
            : ["11 GuideNotApplicable", "14 GuideNotApplicable", "20 GuideNotApplicable"], renamed);
        var (kept, both) = (code[..code.IndexOf("Both", StringComparison.Ordinal)], code[code.IndexOf("Both", StringComparison.Ordinal)..]);
        Assert.Equal(kept + (required ? both.Replace("Coupon = coupon", "Voucher = voucher", StringComparison.Ordinal) : both), await File.ReadAllTextAsync(Path.Combine(repository, "src/Rename.cs"), TestContext.Current.CancellationToken));
    }

    // Karim's build refuses warnings: without the coupon, its variable is never used, and the build would fail, but where he asks
    // not to be told of it.
    [Fact]
    public async Task A_fix_his_own_build_would_refuse_is_not_proposed()
    {
        var repository = checkout.Cloned();
        await File.WriteAllTextAsync(Path.Combine(repository, "Directory.Build.props"), "<Project><PropertyGroup><TreatWarningsAsErrors>true</TreatWarningsAsErrors></PropertyGroup></Project>\n", TestContext.Current.CancellationToken);
        const string code = """
            namespace Checkout;

            public static class Noel
            {
                public static AcmeOrders.Models.OrderRequest Of(string amount)
                {
                    var coupon = "NOEL";
                    return new AcmeOrders.Models.OrderRequest { Amount = amount, CustomerId = amount, Coupon = coupon };
                }
            }

            """;
        await File.WriteAllTextAsync(Path.Combine(repository, "src/Noel.cs"), code, TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(repository, "src/Noel2.cs"), "#pragma warning disable CS0219\n" + code.Replace("class Noel", "class Noel2", StringComparison.Ordinal), TestContext.Current.CancellationToken);
        using var portal = await PortalAsync(Guides);

        var run = await MigrateAsync(repository, portal);

        Assert.Equal((0, string.Empty), (run.ExitCode, run.Errors));
        Assert.Contains("src/Noel.cs:8 coupon retiré · orders.create, requête\n  sans correctif : transformation du guide inapplicable\nsrc/Noel2.cs:9 coupon retiré · orders.create, requête\n  -", run.Output, StringComparison.Ordinal);
        Assert.EndsWith("4 correctifs proposés, rien n'est appliqué sans --apply\n", run.Output, StringComparison.Ordinal);
    }

    // A compiler that cannot load the generator, as one of an older SDK, or that it brings down, still lists the calls.
    [Theory]
    [InlineData("for given; do shift; case \"$given\" in -p:FoundryAsked=*) ;; *) set -- \"$@\" \"$given\" ;; esac; done; exec \"$DOTNET\" \"$@\"")]
    [InlineData("for given; do case \"$given\" in -p:FoundryAsked=*) asked=1 ;; -p:FoundryObservations=*) place=\"${given#*=}\" ;; esac; done; \"$DOTNET\" \"$@\"; code=$?; if [ -n \"$asked\" ]; then for report in \"$place\"/*.sarif; do : > \"$report\"; done; fi; exit $code")]
    public async Task The_calls_are_listed_even_when_the_compiler_cannot_look_for_fixes(string script)
    {
        var repository = checkout.Cloned();
        using var portal = await PortalAsync(Guides);
        var tools = Directory.CreateDirectory(Path.Combine(repository, "..", "tools"));
        var dotnet = ClientGenerateTests.MachinePath().Split(Path.PathSeparator).Select(folder => Path.Combine(folder, "dotnet")).First(File.Exists);
        await File.WriteAllTextAsync(Path.Combine(tools.FullName, "dotnet"), "#!/bin/sh\nDOTNET=" + dotnet + "\n" + script + "\n", TestContext.Current.CancellationToken);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(Path.Combine(tools.FullName, "dotnet"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        var run = await CliRun.In(repository, Variables(portal, tools.FullName + Path.PathSeparator + ClientGenerateTests.MachinePath()), "migrate", "acme-orders", "--to", "3.0.0");

        const string Unsought = "\n  sans correctif : le SDK .NET de ce poste n'a pas pu en chercher, mettez-le à jour\n";
        Assert.Equal((0, string.Empty), (run.ExitCode, run.Errors));
        Assert.Equal("acme-orders 2.4.1 → 3.0.0 · 4 appels touchés\nsrc/Api.cs:118 customerId requis · orders.create, requête" + Unsought + "src/Api.cs:131 customerId requis · orders.create, requête" + Unsought
            + "src/Api.cs:140 coupon retiré · orders.create, requête" + Unsought + "src/OrderView.cs:42 status PENDING retiré · orders.get, réponse 200\n  sans correctif : transformation du guide inapplicable\naucun correctif proposé\n", run.Output);
    }

    // Once the client is generated again at 3.0.0, the code fixed compiles: that is what the next step told is for.
    [Fact]
    public async Task What_apply_leaves_compiles_once_the_client_is_generated_again()
    {
        var repository = checkout.Cloned();
        using var portal = await PortalAsync(Guides);
        Assert.Equal(0, (await MigrateAsync(repository, portal, "--apply")).ExitCode);
        // The one call without fix, which the command leaves to the person.
        var view = Path.Combine(repository, "src/OrderView.cs");
        await File.WriteAllTextAsync(view, (await File.ReadAllTextAsync(view, TestContext.Current.CancellationToken)).Replace("Order_status.PENDING", "Order_status.PAID", StringComparison.Ordinal), TestContext.Current.CancellationToken);

        var updated = await CliRun.In(repository, ClientGenerateTests.Variables(portal.Address, ClientGenerateTests.MachinePath()), "client", "generate", "acme-orders", "--lang", "csharp", "--update");
        using var build = Process.Start(new ProcessStartInfo("dotnet", ["build", "-v:q", "-nologo", "-p:UseSharedCompilation=false", "-nodeReuse:false"]) { WorkingDirectory = repository, RedirectStandardOutput = true, Environment = { ["PATH"] = ClientGenerateTests.MachinePath() } })!;
        var output = await build.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        await build.WaitForExitAsync(TestContext.Current.CancellationToken);

        Assert.True(updated.ExitCode == 0, updated.Described);
        Assert.True(build.ExitCode == 0, output);
    }

    [Fact]
    public async Task A_read_only_file_refuses_them_all()
    {
        var repository = checkout.Cloned();
        using var portal = await PortalAsync(Guides);
        File.SetAttributes(Path.Combine(repository, "src/Api.cs"), FileAttributes.ReadOnly);
        var before = CheckoutRepository.Fingerprint(repository);

        var run = await MigrateAsync(repository, portal, "--apply");

        Assert.Equal((1, string.Empty, "rien n'a été écrit : ces fichiers ont changé depuis leur lecture, sont en lecture seule ou ne peuvent pas être écrits : src/Api.cs. Relancez la commande une fois qu'ils peuvent l'être.\n"), (run.ExitCode, run.Output, run.Errors));
        Assert.Equal(before, CheckoutRepository.Fingerprint(repository));
        File.SetAttributes(Path.Combine(repository, "src/Api.cs"), FileAttributes.Normal);
    }

    private static async Task<LocalAnswers> PortalAsync(Dictionary<string, ChangeGuideViewModel> guides)
    {
        var target = Target();
        return OrdersPortal.Serving(target, await OrdersPortal.ChangesTo(target, guides: guides));
    }

    /// <summary>The contract 3.0.0, which coupon leaves too.</summary>
    private static string Target() => OrdersPortal.Contract("3.0.0").ReplaceLineEndings("\n").Replace("        coupon:\n          type: \"string\"\n", string.Empty, StringComparison.Ordinal);

    private static List<string> Changes(string text, string margin) =>
        [.. text.Split('\n').Where(line => (line.StartsWith(margin + "-", StringComparison.Ordinal) || line.StartsWith(margin + "+", StringComparison.Ordinal)) && !line.StartsWith("---", StringComparison.Ordinal) && !line.StartsWith("+++", StringComparison.Ordinal))
            .Select(line => line[margin.Length..])];

    private static async Task<string> GitAsync(string repository, params string[] arguments)
    {
        using var git = Process.Start(new ProcessStartInfo("git", arguments) { WorkingDirectory = repository, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 })!;
        var output = await git.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        await git.WaitForExitAsync(TestContext.Current.CancellationToken);
        Assert.Equal(0, git.ExitCode);
        return output;
    }

    private static Task<CliRun> MigrateAsync(string repository, LocalAnswers portal, params string[] options) =>
        CliRun.In(repository, Variables(portal, ClientGenerateTests.MachinePath()), ["migrate", "acme-orders", "--to", "3.0.0", .. options]);

    private static Dictionary<string, string> Variables(LocalAnswers portal, string path) =>
        new() { ["LANG"] = "fr_FR.UTF-8", ["FOUNDRY_URL"] = portal.Address, ["FOUNDRY_TOKEN"] = "jeton-de-karim", ["PATH"] = path };
}
