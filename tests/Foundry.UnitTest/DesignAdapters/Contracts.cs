using Foundry.Domain.Design;

namespace Foundry.UnitTest.DesignAdapters;

/// <summary>The reference and hostile contracts of tests/Resources, linked beside the tests, never copied.</summary>
internal static class Contracts
{
    internal static string Text(string relativePath) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "DesignAdapters", relativePath));

    internal static ContractDocument Document(string relativePath) => new(Path.GetFileName(relativePath), Text(relativePath));

    internal static ContractDocument Inline(string content) => new("api.yaml", content);

    /// <summary>A contract of one operation, to read what its schemas become.</summary>
    internal static ContractDocument Of(string version, string operation) =>
        Inline($"openapi: {version}\ninfo: {{title: Order API, version: \"1.3\"}}\npaths:\n{operation}");
}
