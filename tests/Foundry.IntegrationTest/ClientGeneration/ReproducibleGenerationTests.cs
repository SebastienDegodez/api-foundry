using Foundry.Application.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.IntegrationTest.Cli;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The code the pinned Kiota writes for one contract is the same on every machine (FR-405): Kiota sorts the members of the
/// models in the culture it runs in, so that a Danish machine and an image without ICU would order <c>archive_url</c> and
/// <c>archived</c> differently, and a comparison of the generated code would report files nobody touched. Nothing obsolete is
/// written: a new client has no older code to stay compatible with. The Kiota the PATH holds must be the one Foundry pins.
/// </summary>
public sealed class ReproducibleGenerationTests : IDisposable
{
    private const string Contract = """
        openapi: 3.0.3
        info: { title: acme-archives, version: 1.0.0 }
        servers: [{ url: "https://microcks.acme.test/rest/acme-archives/1.0.0" }]
        paths:
          /archives/{position}:
            get:
              operationId: archives.read
              parameters:
                - { name: position, in: path, required: true, schema: { type: integer, format: int32 } }
              responses:
                "200":
                  description: The archive
                  content:
                    application/json:
                      schema: { $ref: "#/components/schemas/Archive" }
        components:
          schemas:
            Archive:
              type: object
              properties:
                archive_url: { type: string }
                archived: { type: boolean }
                merge_commit_sha: { type: string }
                mergeable: { type: boolean }
                merged: { type: boolean }
                review_comment_url: { type: string }
                review_comments: { type: integer }
                review_comments_url: { type: string }
        """;

    private readonly DirectoryInfo work = Directory.CreateTempSubdirectory("foundry-kiota-culture-");

    public void Dispose() => work.Delete(recursive: true);

    [Fact]
    public async Task The_same_contract_gives_the_same_code_on_a_Danish_machine_and_in_an_image_without_ICU()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the machines of the test are shell scripts");

        var danish = await GeneratedAsync("danish", "LANG=da_DK.UTF-8 LC_ALL=da_DK.UTF-8");
        var image = await GeneratedAsync("image", "DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1");

        Assert.Contains("Models/Archive.cs", danish.Keys);
        Assert.Equal(image, danish);
    }

    [Fact]
    public async Task No_obsolete_code_is_written_for_a_new_client()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the machines of the test are shell scripts");

        var generated = await GeneratedAsync("machine", string.Empty);

        Assert.Contains("this[int position]", generated["Archives/ArchivesRequestBuilder.cs"], StringComparison.Ordinal);
        Assert.DoesNotContain(generated, file => file.Value.Contains("[Obsolete(", StringComparison.Ordinal));
    }

    /// <summary>The files the Kiota of the PATH writes, by their path in the folder of the client, on a machine with these variables.</summary>
    private async Task<SortedDictionary<string, string>> GeneratedAsync(string machine, string variables)
    {
        var token = TestContext.Current.CancellationToken;
        var tools = work.CreateSubdirectory(machine + "-tools");
        var repository = work.CreateSubdirectory(machine);
        var kiota = Path.Combine(tools.FullName, "kiota");
        await File.WriteAllTextAsync(kiota, "#!/bin/sh\n" + (variables.Length == 0 ? string.Empty : "export " + variables + "\n") + "exec '" + ClientGenerateTests.Kiota() + "' \"$@\"\n", token);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(kiota, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        var plan = new ApiClientPlanViewModel(ApiIdentity.Of("acme-archives", "1.0.0"), Contract, "csharp", "AcmeArchivesClient", "AcmeArchives",
            "src/Generated/AcmeArchives", ClientGenerateTests.Pinned())
        { ContractFile = "src/Generated/AcmeArchives-1.0.0.openapi.yaml" };
        await ClientGenerationModule.GenerateAsync(plan, tools.FullName, repository.FullName, token);

        var folder = Path.Combine(repository.FullName, plan.Folder);
        return new SortedDictionary<string, string>(
            Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
                .Where(file => Path.GetFileName(file) != ".kiota.log")
                .ToDictionary(file => Path.GetRelativePath(folder, file).Replace('\\', '/'), File.ReadAllText),
            StringComparer.Ordinal);
    }
}
