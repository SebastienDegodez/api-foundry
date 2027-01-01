using System.Text;
using Foundry.Application.Catalogue;
using Foundry.Infrastructure.Yaml;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IUncommentedContracts"/>: each comment (<see cref="YamlComments"/>) becomes <c>#…</c>, and the rest of the text is copied
/// as it is. A text whose comments cannot be told is refused whole.
/// </summary>
internal sealed class YamlUncommentedContracts : IUncommentedContracts
{
    private const string Mark = "#…";

    public string WithoutComments(string written)
    {
        var content = written.TrimStart(YamlComments.ByteOrder);
        var shown = new StringBuilder(content.Length);
        var copied = 0;
        foreach (var (start, end) in YamlComments.In(content) ?? throw new CatalogueContractUnavailableException())
        {
            shown.Append(content.AsSpan(copied, start - copied)).Append(Mark);
            copied = end;
        }

        return shown.Append(content.AsSpan(copied)).ToString();
    }
}
