using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using YamlDotNet.Core;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// Anti-Corruption Layer of the contract audit (E1.9): reads an OpenAPI 3.x document, YAML or JSON, as a YAML node tree,
/// which keeps the line of each node (YamlDotNet's parser events: the Microsoft.OpenApi model drops lines, which a SARIF
/// report needs), and translates it into a <see cref="ContractOutline"/>. Collects each operation's responses, every
/// <c>$ref</c> with its line, every JSON pointer the document declares, and the names of parameters (headers aside) and of
/// schema properties; never the content of an example. For the security rules (E1.18) it also collects each operation's
/// traits and the marks of the document: open or unbounded schemas, servers over plain HTTP or without description. Reads
/// only: no rule is applied here. A document that would make the walk loop or grow beyond its own text (a recursive
/// anchor, an alias bomb) and a key written twice in one mapping (an example's own value aside) are not readable: they are
/// refused with their reason, never walked.
/// </summary>
internal sealed class YamlContractOutlines : IContractOutlines
{
    private const int CodePointLimit = 8 * 1024 * 1024;

    /// <summary>Nodes a walk may visit beyond the document's length: a document without alias never has more nodes than characters.</summary>
    private const int NodeAllowance = 10_000;

    public ContractOutline Outline(string content)
    {
        try
        {
            return Outlined(content);
        }
        catch (ContractNotReadableException)
        {
            throw;
        }
#pragma warning disable CA1031 // Whatever the parser fails with, the contract is not readable.
        catch (Exception broken)
#pragma warning restore CA1031
        {
            throw new ContractNotReadableException(broken);
        }
    }

    private static ContractOutline Outlined(string content)
    {
        if (content.EnumerateRunes().Count() > CodePointLimit)
        {
            throw new ContractNotReadableException(ContractNotReadableReason.TooLarge);
        }
        var root = Nodes.Mapping(Document(content)) ?? throw new ContractNotReadableException();
        RequireOpenApi3(root);
        var walk = new OutlineWalk(content.Length + NodeAllowance);
        walk.Visit(root);
        walk.Servers();
        return new ContractOutline(
            Identity(root),
            new OutlineBody(
                new OperationOutlines([.. walk.Operations]),
                new OutlineFacts(
                    new ContractTerms(new ContractReferences(walk.References, walk.Declared), new PropertyNames([.. walk.Names], [.. walk.Inputs()])),
                    new ContractMarks([.. walk.Marks()]))));
    }

    private static YamlNode Document(string content)
    {
        try
        {
            return Compose(content);
        }
        catch (YamlException notYaml)
        {
            return Json(content, notYaml);
        }
    }

    /// <summary>JSON indented with tabs: a tab outside a string is only whitespace, never a YAML indentation.</summary>
    private static YamlNode Json(string content, YamlException notYaml)
    {
        if (!content.AsSpan().Trim().StartsWith("{", StringComparison.Ordinal))
        {
            throw new ContractNotReadableException(notYaml);
        }
        try
        {
            return Compose(content.Replace('\t', ' '));
        }
        catch (YamlException notJson)
        {
            throw new ContractNotReadableException(notJson);
        }
    }

    private static YamlNode Compose(string content) => YamlTree.Compose(content) ?? throw new ContractNotReadableException();

    private static void RequireOpenApi3(YamlMapping root)
    {
        if (Nodes.Scalar(Nodes.Value(root, "openapi")) is not { } version || !version.StartsWith("3.", StringComparison.Ordinal))
        {
            throw new ContractNotReadableException();
        }
    }

    private static ApiIdentity Identity(YamlMapping root)
    {
        var info = Nodes.Mapping(Nodes.Value(root, "info"));
        return ApiIdentity.Of(NotBlank(info, "title"), NotBlank(info, "version"));
    }

    private static string NotBlank(YamlMapping? info, string key) =>
        info is not null && Nodes.Scalar(Nodes.Value(info, key)) is { } text && !string.IsNullOrWhiteSpace(text)
            ? text
            : throw new ContractNotReadableException();
}
