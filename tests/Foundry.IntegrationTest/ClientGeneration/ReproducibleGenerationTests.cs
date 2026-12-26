using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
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

    private static readonly ApiName Archives = new("acme-archives");

    private readonly DirectoryInfo work = Directory.CreateTempSubdirectory("foundry-kiota-culture-");

    public void Dispose() => work.Delete(recursive: true);

    [Theory]
    [InlineData("csharp", "Models/Archive.cs")]
    [InlineData("python", "models/archive.py")]
    [InlineData("java", "models/Archive.java")]
    public async Task The_same_contract_gives_the_same_code_on_a_Danish_machine_and_in_an_image_without_ICU(string language, string model)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the machines of the test are shell scripts");

        var danish = await GeneratedAsync("danish", "LANG=da_DK.UTF-8 LC_ALL=da_DK.UTF-8", ClientName.Of(Archives, ClientLanguage.Of(language)));
        var image = await GeneratedAsync("image", "DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1", ClientName.Of(Archives, ClientLanguage.Of(language)));

        Assert.Contains(model, danish.Keys);
        Assert.Equal(image, danish);
    }

    [Fact]
    public async Task No_obsolete_code_is_written_for_a_new_client()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the machines of the test are shell scripts");

        var generated = await GeneratedAsync("machine", string.Empty, ClientName.Of(Archives));

        Assert.Contains("this[int position]", generated["Archives/ArchivesRequestBuilder.cs"], StringComparison.Ordinal);
        Assert.DoesNotContain(generated, file => file.Value.Contains("[Obsolete(", StringComparison.Ordinal));
    }

    // Kiota writes the code of a package Python cannot import in a folder « _ » of it: Foundry never asks for such a package.
    [Theory]
    [InlineData("class", "api_class_client.py")]
    [InlineData("list", "api_list_client.py")]
    [InlineData("None", "api_none_client.py")]
    [InlineData("3d-secure", "api3d_secure_client.py")]
    [InlineData("Acme Archives/v2", "acme_archives_v2_client.py")]
    public async Task The_package_of_an_API_whose_name_Python_reserves_holds_its_client_at_its_root(string api, string client)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the machines of the test are shell scripts");

        Assert.Contains(client, (await GeneratedAsync("machine", string.Empty, ClientName.Of(new ApiName(api), ClientLanguage.Python))).Keys);
    }

    // Kiota writes the code of a package Java or its own libraries reserve in a folder « escaped », under another name.
    [Theory]
    [InlineData("class", "ApiClassClient.java", "package generated.apiclass;")]
    [InlineData("map", "ApiMapClient.java", "package generated.apimap;")]
    [InlineData("Collection", "ApiCollectionClient.java", "package generated.apicollection;")]
    [InlineData("3d-secure", "Api3dSecureClient.java", "package generated.api3dsecure;")]
    public async Task The_package_of_an_API_whose_name_Java_reserves_holds_its_client_at_its_root(string api, string client, string package)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the machines of the test are shell scripts");

        Assert.StartsWith(package, (await GeneratedAsync("machine", string.Empty, ClientName.Of(new ApiName(api), ClientLanguage.Java)))[client], StringComparison.Ordinal);
    }

    /// <summary>The files the Kiota of the PATH writes, by their path in the folder of the client, on a machine with these variables.</summary>
    private async Task<SortedDictionary<string, string>> GeneratedAsync(string machine, string variables, ClientName client)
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

        var plan = new ApiClientPlanViewModel(ApiIdentity.Of("acme-archives", "1.0.0"), Contract, client.Language.Value, client.ClassName, client.Namespace,
            client.Folder, ClientGenerateTests.Pinned())
        { ContractFile = new ContractFile(client, new ApiVersion("1.0.0")).RepositoryPath };
        await ClientGenerationModule.GenerateAsync(plan, new KiotaOnPath(tools.FullName), repository.FullName, token);

        var folder = Path.Combine(repository.FullName, plan.Folder);
        return new SortedDictionary<string, string>(
            Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
                .Where(file => Path.GetFileName(file) != ".kiota.log")
                .ToDictionary(file => Path.GetRelativePath(folder, file).Replace('\\', '/'), File.ReadAllText),
            StringComparer.Ordinal);
    }
}
