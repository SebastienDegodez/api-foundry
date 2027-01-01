using Foundry.Domain.Proposal;
using Foundry.Infrastructure.Yaml;

namespace Foundry.Infrastructure.Proposals;

/// <summary>The words of a contract an evolution is looked for in: the same line ends whatever its file has, and every comment hidden.</summary>
internal static class SearchedContracts
{
    /// <summary>The words of the contract; none when its comments cannot be told from its text.</summary>
    public static ContractWords? WordsOf(string written)
    {
        // A file written on Windows is read as the others, so that a passage of several lines is found.
        var text = written.Replace("\r\n", "\n", StringComparison.Ordinal);
        if (YamlComments.In(text) is not { } comments)
        {
            return null;
        }

        var searched = text.ToCharArray();
        foreach (var (start, end) in comments)
        {
            searched.AsSpan(start, end - start).Clear();
        }

        return new(text, new string(searched));
    }
}
