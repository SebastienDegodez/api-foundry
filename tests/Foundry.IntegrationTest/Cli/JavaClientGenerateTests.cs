using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.Messages;
using Foundry.IntegrationTest.ClientGeneration;
using Foundry.IntegrationTest.Containers;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// <c>foundry client generate &lt;api&gt; --ops &lt;operations&gt; --lang java [--update]</c> (EP-004-S16, FR-401, FR-405,
/// FR-410): the command line, run in a temporary repository checkout-service, asks a Foundry host started on a real port for the
/// contract its catalogue serves from the shared Microcks, and has the Kiota of the PATH write the package generated.acmepayments
/// of the operations asked, with its lock (AC-01). A Java program that gives no address then calls refunds.create with the
/// nominal example and is answered by the mock (AC-02). With 2.4.0 in force, the lock alone gives the code of 2.3.0 again, byte
/// for byte (AC-04), and <c>--update</c> moves it to 2.4.0 without touching what Karim wrote beside it, nor the .NET and Python
/// clients of the same API (AC-03). The Kiota the PATH holds must be the one Foundry pins.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class JavaClientGenerateTests(SharedInfrastructure infrastructure, JavaConsumer java) : IClassFixture<StartedContainers>, IClassFixture<JavaConsumer>, IDisposable
{
    private const string Refunds = "/payments/{paymentId}/refunds#POST";

    /// <summary>acme-payments under a name no other test imports: its version in force moves.</summary>
    private const string Moving = "acme-payments-java";

    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("checkout-service-");

    public void Dispose() => repository.Delete(recursive: true);

    // AC-01, AC-02: only refunds.create is written, with its lock; without an address, its call is answered by the mock.
    [Fact]
    public async Task Karim_generates_the_Java_client_of_refunds_create_which_calls_the_mock_by_default()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/kiota-client/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        using var host = await LockedClientGenerateTests.StartedAsync(infrastructure, token);

        var run = await Generate(host, "acme-payments", "java", "--ops", "refunds.create");

        Assert.True(run.ExitCode == 0, run.Described);
        var packages = string.Join(' ', new PinnedKiota().PackagesOf(ClientLanguage.Java).Select(package => package.Name + ":" + package.Version));
        Assert.Equal("Kiota " + ClientGenerateTests.Pinned() + " wrote the client of acme-payments 2.3.0 in src/main/java/generated/acmepayments/ (AcmePaymentsClient).\n"
            + "Its packages, as Kiota lists them, for Java " + JavaConsumer.Oldest + " or later, to declare in Maven or Gradle (groupId:artifactId:version): " + packages + "\n", run.Output);
        var generated = Path.Combine(repository.FullName, "src", "main", "java", "generated", "acmepayments");
        Assert.Equal(["acmepayments"], Directory.EnumerateFileSystemEntries(Path.GetDirectoryName(generated)!).Select(Path.GetFileName));
        Assert.Equal(["payments/item/refunds/RefundsRequestBuilder.java: post"], Operations(generated));
        Assert.Equal(("../acme-payments-2.3.0.openapi.yaml", Refunds, ClientGenerateTests.Pinned()), await LockedClientGenerateTests.LockOf(generated, token));
        using var lockFile = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(generated, "kiota-lock.json"), token));
        Assert.Equal(("AcmePaymentsClient", "generated.acmepayments", "Java"), (lockFile.RootElement.GetProperty("clientClassName").GetString(),
            lockFile.RootElement.GetProperty("clientNamespaceName").GetString(), lockFile.RootElement.GetProperty("language").GetString()));

        Write("src/main/java/com/acme/checkout/Refunds.java", """
            package com.acme.checkout;

            import com.microsoft.kiota.authentication.AnonymousAuthenticationProvider;
            import com.microsoft.kiota.bundle.DefaultRequestAdapter;
            import generated.acmepayments.AcmePaymentsClient;
            import generated.acmepayments.models.Refund;
            import generated.acmepayments.models.RefundRequest;
            import generated.acmepayments.models.RefundRequestReason;

            public final class Refunds {
                public static void main(String[] arguments) {
                    // No address given: the client aims at the first server of the contract, the mock of acme-payments.
                    AcmePaymentsClient client = new AcmePaymentsClient(new DefaultRequestAdapter(new AnonymousAuthenticationProvider()));
                    RefundRequest asked = new RefundRequest();
                    asked.setAmount(2500L);
                    asked.setCurrency("EUR");
                    asked.setReason(RefundRequestReason.CUSTOMER_REQUEST);
                    Refund refunded = client.payments().byPaymentId("pay_31Fz9c").refunds().post(asked);
                    System.out.println(refunded.getRefundId() + " " + refunded.getStatus().getValue());
                }
            }
            """);
        var called = await java.CallAsync(repository, "com.acme.checkout.Refunds", token);

        Assert.True(called.ExitCode == 0, called.Output);
        Assert.Equal("rf_7Hk2Qa ACCEPTED", called.Output.Trim());
        // The Java the command gives, in both languages, is the one that has just compiled and run this client.
        Assert.All([Language.English, Language.French], language =>
            Assert.Contains(" Java " + JavaConsumer.Oldest + " ", MessageBundle.ForCommandLine(language).Text("client.packages.java", packages), StringComparison.Ordinal));
    }

    // AC-02: an API named as a segment of its own paths (orders), or as a part of one (order), at the root and deeper, or whose
    // name Java cannot take for a package: each operation is called, a server of the test telling the paths it receives.
    [Theory]
    [InlineData("orders", "orders", "OrdersClient")]
    [InlineData("order", "order", "OrderClient")]
    [InlineData("3d-secure", "api3dsecure", "Api3dSecureClient")]
    public async Task The_client_of_an_API_calls_every_operation_whatever_its_name(string api, string package, string client)
    {
        var token = TestContext.Current.CancellationToken;
        string[] paths = ["/orders", "/orders/{id}", "/customers/{id}/orders", "/suborders", "/orders-archive"];
        using var portal = new LocalAnswers(200, JsonSerializer.Serialize(new { name = api, version = "1.0.0", content = ClientGenerateTests.ContractOf(api, paths) }));

        var run = await CliRun.In(repository.FullName, ClientGenerateTests.Variables(portal.Address, ClientGenerateTests.MachinePath()), "client", "generate", api, "--lang", "java");
        Assert.True(run.ExitCode == 0, run.Described);
        Write("src/main/java/com/acme/checkout/Orders.java", Program(package, client));
        var called = await java.CallAsync(repository, "com.acme.checkout.Orders", token);

        Assert.Equal("/orders o1\n/orders/42 o1\n/customers/7/orders o1\n/suborders o1\n/orders-archive o1\n", called.Output);
    }

    /// <summary>A program that calls each operation of the client of that package on a server of its own, and says the path received.</summary>
    private static string Program(string package, string client) => $$"""
        package com.acme.checkout;

        import com.microsoft.kiota.authentication.AnonymousAuthenticationProvider;
        import com.microsoft.kiota.bundle.DefaultRequestAdapter;
        import com.sun.net.httpserver.HttpServer;
        import generated.{{package}}.{{client}};
        import java.net.InetAddress;
        import java.net.InetSocketAddress;
        import java.nio.charset.StandardCharsets;

        public final class Orders {
            public static void main(String[] arguments) throws Exception {
                HttpServer server = HttpServer.create(new InetSocketAddress(InetAddress.getLoopbackAddress(), 0), 0);
                server.createContext("/", exchange -> {
                    System.out.print(exchange.getRequestURI().getPath() + " ");
                    byte[] answer = "{\"id\":\"o1\"}".getBytes(StandardCharsets.UTF_8);
                    exchange.getResponseHeaders().set("Content-Type", "application/json");
                    exchange.sendResponseHeaders(200, answer.length);
                    exchange.getResponseBody().write(answer);
                    exchange.close();
                });
                server.start();
                try {
                    DefaultRequestAdapter adapter = new DefaultRequestAdapter(new AnonymousAuthenticationProvider());
                    adapter.setBaseUrl("http://127.0.0.1:" + server.getAddress().getPort());
                    {{client}} client = new {{client}}(adapter);
                    System.out.println(client.orders().get().getId());
                    System.out.println(client.orders().byId("42").get().getId());
                    System.out.println(client.customers().byId("7").orders().get().getId());
                    System.out.println(client.suborders().get().getId());
                    System.out.println(client.ordersArchive().get().getId());
                } finally {
                    server.stop(0);
                }
            }
        }
        """;

    // AC-03, AC-04: the lock gives 2.3.0 again, byte for byte, while 2.4.0 is in force; --update moves to 2.4.0. What Karim wrote
    // beside the client, and the .NET and Python clients of the same API with their own locks, keep every byte.
    [Fact]
    public async Task The_lock_gives_the_same_Java_code_again_until_update_moves_it_and_touches_nothing_else()
    {
        var token = TestContext.Current.CancellationToken;
        LockedClientGenerateTests.ImportPaymentsAs(infrastructure, Moving, "2.3.0");
        using var host = await LockedClientGenerateTests.StartedAsync(infrastructure, token);
        var generated = Path.Combine(repository.FullName, "src", "main", "java", "generated", "acmepaymentsjava");
        Write("src/main/java/com/acme/checkout/RefundsExtension.java", "package com.acme.checkout;\n\nfinal class RefundsExtension { } // é\r\n");
        await GeneratedAsync(host, "java", "--ops", "refunds.create");
        await GeneratedAsync(host, "csharp", "--ops", "refunds.get");
        await GeneratedAsync(host, "python", "--ops", "payments.list");
        var reviewed = LockedClientGenerateTests.Checksums(repository);

        LockedClientGenerateTests.ImportPaymentsAs(infrastructure, Moving, "2.4.0");
        await host.Services.GetRequiredService<ProjectCatalogueUseCase>().HandleAsync(new ProjectCatalogueCommand(PassId.New()), token);

        // AC-04: the code is removed, its lock kept; twice, the same files come back.
        foreach (var file in Directory.EnumerateFiles(generated, "*.java", SearchOption.AllDirectories))
        {
            File.Delete(file);
        }
        Assert.Contains("acme-payments-java 2.3.0 in src/main/java/generated/acmepaymentsjava/", await GeneratedAsync(host, "java"), StringComparison.Ordinal);
        Assert.Equal(reviewed, LockedClientGenerateTests.Checksums(repository));
        await GeneratedAsync(host, "java");
        Assert.Equal(reviewed, LockedClientGenerateTests.Checksums(repository));

        // AC-03: --update moves the operation of the Java lock to 2.4.0, with refundReference, and nothing outside its folder.
        Assert.Contains("acme-payments-java 2.4.0 in src/main/java/generated/acmepaymentsjava/", await GeneratedAsync(host, "java", "--update"), StringComparison.Ordinal);
        Assert.Equal(("../acme-payments-java-2.4.0.openapi.yaml", Refunds, ClientGenerateTests.Pinned()), await LockedClientGenerateTests.LockOf(generated, token));
        Assert.Contains("getRefundReference", await File.ReadAllTextAsync(Path.Combine(generated, "models", "RefundRequest.java"), token), StringComparison.Ordinal);
        Assert.Single(Operations(generated));
        var updated = LockedClientGenerateTests.Checksums(repository);
        Assert.Equal(reviewed.Keys, updated.Keys);
        Assert.All(reviewed.Where(file => !file.Key.StartsWith("src/main/java/generated/", StringComparison.Ordinal)), file => Assert.Equal(file.Value, updated[file.Key]));
    }

    private async Task<string> GeneratedAsync(ClientGenerateTests.ClientHost host, string language, params string[] options)
    {
        var run = await Generate(host, Moving, language, options);
        Assert.True(run.ExitCode == 0, run.Described);
        return run.Output;
    }

    private Task<CliRun> Generate(ClientGenerateTests.ClientHost host, string api, string language, params string[] options) =>
        CliRun.In(repository.FullName, ClientGenerateTests.Variables(host.Address, ClientGenerateTests.MachinePath()), ["client", "generate", api, "--lang", language, .. options]);

    private void Write(string path, string text)
    {
        var file = Path.Combine(repository.FullName, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }

    /// <summary>The operations of the client: the method of each request it builds, named by Kiota after its verb.</summary>
    private static List<string> Operations(string generated) =>
        [.. Directory.EnumerateFiles(generated, "*RequestBuilder.java", SearchOption.AllDirectories)
            .SelectMany(file => File.ReadLines(file).SelectMany(line => line.Split("new RequestInformation(HttpMethod.").Skip(1))
                .Select(rest => Path.GetRelativePath(generated, file).Replace('\\', '/') + ": " + rest[..rest.IndexOf(',', StringComparison.Ordinal)].ToLowerInvariant()))
            .Order(StringComparer.Ordinal)];
}
