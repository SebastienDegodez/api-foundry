using System.Text;
using Foundry.Application.Catalogue;
using Foundry.Infrastructure.OpenApi;
using YamlDotNet.Core;
using YamlDotNet.Core.Tokens;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IUncommentedContracts"/>: the scanner of YAML (a JSON contract is YAML too) tells the comments from the texts that only
/// look like one, a <c>#</c> in quotes or in a block; each becomes <c>#…</c>, and the rest of the text is copied as it is. A text beyond
/// the reading limits or that is not YAML is refused whole.
/// </summary>
internal sealed class YamlUncommentedContracts : IUncommentedContracts
{
    private const string Mark = "#…";

    /// <summary>A mark of byte order that starts a file is none of its text: the scanner takes it for a word.</summary>
    private const char ByteOrder = '\uFEFF';

    public string WithoutComments(string content)
    {
        var text = content.TrimStart(ByteOrder);
        try
        {
            return ContractGuard.IsWithinLimits(text) ? Marked(text) : throw new CatalogueContractUnavailableException();
        }
        catch (Exception unreadable) when (unreadable is InvalidOperationException or ArgumentException)
        {
            throw new CatalogueContractUnavailableException(unreadable);
        }
    }

    private static string Marked(string content)
    {
        var shown = new StringBuilder(content.Length);
        var copied = 0;
        var scanner = new Scanner(new StringReader(content), skipComments: false);
        while (scanner.MoveNext())
        {
            if (scanner.Current is Comment comment)
            {
                shown.Append(content.AsSpan(copied, (int)comment.Start.Index - copied)).Append(Mark);
                copied = (int)comment.End.Index;
            }
        }

        return shown.Append(content.AsSpan(copied)).ToString();
    }
}
