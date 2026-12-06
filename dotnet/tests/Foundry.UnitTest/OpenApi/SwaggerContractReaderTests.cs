using System.Text.Json;

namespace Foundry.UnitTest.OpenApi;

/// <summary>
/// The reader reads every reference contract the Java tests read (OpenAPI 3.0 and 3.1, small and large) as the Java reader does:
/// the outline of what it reads (operations, parameters, bodies, responses, every schema) is the one frozen from the Java reader
/// by <c>scripts/migration/ReaderOutline.java</c> in <c>docs/migration/golden/openapi-reader/outlines.json</c>. A contract the Java
/// reader refuses is refused here; the ones it fails on with a null pointer (no <c>info</c>) or a stack overflow (a dense graph of references) are refused too.
/// </summary>
public sealed class SwaggerContractReaderTests
{
    private const string Golden = "docs/migration/golden/openapi-reader/outlines.json";

    public static TheoryData<string> Contracts()
    {
        var data = new TheoryData<string>();
        foreach (var contract in JsonDocument.Parse(RepositoryFiles.Read(Golden)).RootElement.EnumerateObject())
        {
            data.Add(contract.Name);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Contracts))]
    public void ReadsAsTheJavaReaderDoes(string contract)
    {
        var expected = JsonDocument.Parse(RepositoryFiles.Read(Golden)).RootElement.GetProperty(contract).GetProperty("outline").GetString()!;
        if (expected.StartsWith("FAILED NullPointerException", StringComparison.Ordinal)
            || expected.StartsWith("FAILED StackOverflowError", StringComparison.Ordinal))
        {
            expected = "REFUSED\n";
        }

        Assert.Equal(expected, OpenApiOutline.Of(RepositoryFiles.Read(contract), Path.GetFileName(contract)));
    }

    [Fact]
    public void FreezesEveryContractTheJavaTestsRead()
    {
        Assert.Equal(191, Contracts().Count);
    }
}
