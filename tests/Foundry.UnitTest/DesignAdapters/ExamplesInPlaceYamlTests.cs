using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.DesignAdapters;

/// <summary>
/// The examples the folder of an API already delivers, read for a run merged into its examples file (#986): that file whatever
/// its extension, and the YAML files beside it. What the report makes of them is in resource-identifiers.feature.
/// </summary>
public sealed class ExamplesInPlaceYamlTests : IDisposable
{
    private const string Close = "POST /claims/{claimId}/close";

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-in-place-").FullName;

    [Theory]
    [InlineData("claims.examples.yaml")]
    [InlineData("claims.examples.txt")]
    public async Task ABodyWrittenAsJsonTextAndAHeaderAreReadAsTheMockReceivesThem(string file)
    {
        var text = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n  name: Claims API\n  version: \"1.0\"\noperations:\n  " + Close + ":\n"
            + "    nominal:\n      request:\n        parameters:\n          claimId: CL-7\n        headers:\n          X-Desk: north\n        body: '{\"outcome\": \"paid\", \"notes\": [1, 2]}'\n"
            + "      response:\n        status: \"202\"\n    empty:\n    bare: {}\n  odd: text\n";
        File.WriteAllText(Path.Combine(folder, file), text);
        File.WriteAllText(Path.Combine(folder, "another-version.yaml"), text.Replace("\"1.0\"", "\"0.9\"", StringComparison.Ordinal));
        File.WriteAllText(Path.Combine(folder, "another-kind.yaml"), text.Replace("APIExamples", "APIMetadata", StringComparison.Ordinal));
        File.WriteAllText(Path.Combine(folder, "broken.yaml"), "operations: [unclosed\n");
        File.WriteAllText(Path.Combine(folder, "notes.txt"), text);

        var read = await DesignModule.ApiFolderMergedInto(Path.Combine(folder, file))
            .ReadAsync(ApiIdentity.Of("Claims API", "1.0"), TestContext.Current.CancellationToken);

        Assert.Equal(["nominal", "bare"], read.InPlace.Select(example => example.Key.Name.Value));
        Assert.All(read.InPlace, example => Assert.Equal(Close, example.Key.Operation.Value));
        var nominal = read.InPlace[0].Exchange;
        Assert.Equal("{\"outcome\":\"paid\",\"notes\":[1,2]}", nominal.Request.Body!.Json);
        Assert.Equal("\"CL-7\"", nominal.Request.Parameters.Value("claimId")!.Json);
        Assert.Equal("north", nominal.Request.Parameters.Header("X-Desk"));
        Assert.Equal("202", nominal.Response.Status);
        Assert.Null(read.InPlace[1].Exchange.Request.Body);
    }

    public void Dispose() => Directory.Delete(folder, recursive: true);
}
