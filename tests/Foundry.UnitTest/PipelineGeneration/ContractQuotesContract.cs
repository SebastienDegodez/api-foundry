namespace Foundry.UnitTest.PipelineGeneration;

/// <summary>
/// Contract Quotes 1.0 (tests/Resources/cli/reference/contract-quotes-1.0), the contract of the dispatcher proof of concept
/// (#626) widened to each case the generation varies: <c>GET /contracts/{contractId}</c> declares a 404 on its path
/// parameter, <c>GET /ranks/{rank}</c> varies only its path (Microcks infers its dispatcher), <c>GET /holders/{holderId}</c>
/// is secured and declares 401 and 404, <c>POST /contracts/quotes</c> bounds its amount, and <c>POST /contracts/renewals</c>
/// declares a 404 its body cannot tell from its nominal. For the bindings of pipeline-dispatchers.feature.
/// </summary>
internal static class ContractQuotesContract
{
    public const string Name = "Contract Quotes 1.0";

    private const string HolderParameter = "- {name: holderId, in: path, required: true, schema: {type: string}}";

    public static string Yaml() =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "PipelineGeneration", "reference", "contract-quotes-1.0.yaml"));

    /// <summary>The same contract, the holder's identifier given that example (written in single quotes: no escape).</summary>
    public static string WithHolderExample(string example) =>
        Yaml().Replace(HolderParameter, HolderParameter[..^1] + ", example: '" + example.Replace("'", "''", StringComparison.Ordinal) + "'}", StringComparison.Ordinal);
}
