using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.IntegrationTest.Containers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// The command of the « SDK » tab (EP-004-S20, EP-004-S22, FR-410): in a language of Kiota, Karim copies
/// the command the portal answers, with the API and the operation in it, and pastes it in a shell opened in checkout-service,
/// where <c>foundry</c> is in the PATH. The command run is the one the host answers, never written again here. A host that
/// carries no proof, or the proof of another Kiota, gives the same commands without any proof beside them.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class SdkCardCommandTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IDisposable
{
    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("checkout-service-");
    private readonly DirectoryInfo tools = Directory.CreateTempSubdirectory("foundry-in-path-");

    public void Dispose()
    {
        repository.Delete(recursive: true);
        tools.Delete(recursive: true);
    }

    [Theory]
    [InlineData("csharp", "src/Generated/AcmePayments", "Payments/Item/Refunds/RefundsRequestBuilder.cs")]
    [InlineData("python", "src/generated/acme_payments", "payments/item/refunds/refunds_request_builder.py")]
    [InlineData("java", "src/main/java/generated/acmepayments", "payments/item/refunds/RefundsRequestBuilder.java")]
    [InlineData("typescript", "src/api/generated/acmePayments", "payments/item/refunds/index.ts")]
    public async Task The_command_copied_from_the_card_writes_the_code_of_refunds_create_as_it_is(string language, string folder, string operation)
    {
        var token = TestContext.Current.CancellationToken;
        using var host = await StartedAsync(ClientGenerateTests.Pinned(), token);
        var copied = (await CardAsync(host, language, token)).GetProperty("commands").GetProperty("operations").GetString()!
            .Replace("{api}", "acme-payments", StringComparison.Ordinal).Replace("{operation}", "refunds.create", StringComparison.Ordinal);

        var run = await PastedAsync(copied, host.Address, token);

        Assert.True(run.ExitCode == 0, copied + "\n" + run.Output);
        var generated = Path.Combine(repository.FullName, folder);
        Assert.True(File.Exists(Path.Combine(generated, operation)), run.Output);
        Assert.Equal((1, ClientGenerateTests.Pinned()), (Directory.EnumerateFiles(generated, Path.GetFileName(operation), SearchOption.AllDirectories)
                .Count(file => file.EndsWith(string.Join('/', operation.Split('/')[^2..]), StringComparison.Ordinal)),
            (await LockedClientGenerateTests.LockOf(generated, token)).Item3));
        Assert.Equal("/payments/{paymentId}/refunds#POST", (await LockedClientGenerateTests.LockOf(generated, token)).Item2);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("1.39.0")]
    public async Task Without_the_proof_of_the_Kiota_pinned_each_language_gives_its_commands_and_no_proof(string? proved)
    {
        var token = TestContext.Current.CancellationToken;
        using var host = await StartedAsync(proved, token);

        foreach (var language in ClientLanguage.Delivered)
        {
            var card = await CardAsync(host, language.Value, token);
            Assert.Equal(JsonValueKind.Null, card.GetProperty("proof").ValueKind);
            Assert.Equal("foundry client generate {api} --lang " + language.Value, card.GetProperty("commands").GetProperty("client").GetString());
        }
        Assert.Equal("experimental", (await CardAsync(host, "dart", token)).GetProperty("maturity").GetString());
    }

    /// <summary>What the portal answers for the card of a language.</summary>
    private static async Task<JsonElement> CardAsync(ProvedHost host, string language, CancellationToken token)
    {
        using var client = new HttpClient { BaseAddress = new Uri(host.Address) };
        var generator = await client.GetFromJsonAsync<JsonElement>("api/portal/client-generator", token);
        return generator.GetProperty("languages").EnumerateArray().Single(found => found.GetProperty("language").GetString() == language);
    }

    /// <summary>The command, as copied, in a shell opened in the repository, the <c>foundry</c> of this build in the PATH.</summary>
    private Task<ProcessRun> PastedAsync(string command, string foundry, CancellationToken token)
    {
        var installed = Path.Combine(tools.FullName, "foundry");
        File.WriteAllText(installed, "#!/bin/sh\nexec dotnet '" + Path.Combine(AppContext.BaseDirectory, "foundry.dll") + "' \"$@\"\n");
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(installed, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        return ProcessRun.Of("env", ["FOUNDRY_URL=" + foundry, "LANG=en_US.UTF-8", "PATH=" + tools.FullName + Path.PathSeparator + ClientGenerateTests.MachinePath(), "sh", "-c", command],
            repository.FullName, TimeSpan.FromMinutes(2), token);
    }

    private async Task<ProvedHost> StartedAsync(string? proved, CancellationToken token)
    {
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/kiota-client/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        var host = new ProvedHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'), proved);
        host.UseKestrel(0);
        host.StartServer();
        await host.ServeAsync(token);
        return host;
    }

    /// <summary>A host whose build carries, in each language, the record the CI writes for this version of Kiota; none without one.</summary>
    private sealed class ProvedHost(string microcks, string? proved) : ClientGenerateTests.ClientHost(microcks)
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.AddSingleton<IGeneratorProofs>(new PublishedKiotaProof(language =>
                proved is null ? null : new MemoryStream(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(
                    new { language = language.Value, version = proved, provedAt = "2026-12-08T06:00:00Z", contract = "order-api-1.3", examples = 12 }))))));
        }
    }
}
